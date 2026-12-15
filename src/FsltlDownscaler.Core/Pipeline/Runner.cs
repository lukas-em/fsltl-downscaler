using System.Collections.Concurrent;
using FsltlDownscaler.Dds;
using FsltlDownscaler.Package;
using FsltlDownscaler.Processing;
using FsltlDownscaler.Safety;

namespace FsltlDownscaler.Pipeline;

public sealed record RunResult(int Replaced, int Failed, long BytesBefore, long BytesAfter, string SessionDir, string Status, List<string> Errors);

/// <summary>Executes a plan: replaces textures, then updates layout.json and manifest.json once.</summary>
public static class Runner
{
    private sealed record Done(string RelPath, long OldLayoutSize, long NewSize, long FileTime, bool InLayout);

    /// <summary>
    /// With <see cref="BackupMode.Zip"/> the run keeps its originals in a folder like <see cref="BackupMode.Folder"/>.
    /// The caller packs them afterwards with <see cref="BackupSession.CompressToZip"/>.
    /// </summary>
    /// <param name="originalsHeldElsewhere">
    /// Package-relative paths whose original an older run of the restore chain already holds (see <see cref="HeldByChain"/>).
    /// These files are replaced without a backup of their own, so a second run (e.g. 1024 px, then 512 px) doesn't back up
    /// the 1024 px files again. Restore then has to undo the whole chain, which it always does.
    /// </param>
    public static RunResult Execute(PackageContext pkg, Plan plan, string backupBaseDir, Action<string> log, CancellationToken ct,
        IProgress<(int Done, int Total)>? progress = null, BackupMode mode = BackupMode.Folder, ISet<string>? originalsHeldElsewhere = null)
    {
        var layout = LayoutFile.Load(pkg.LayoutPath);
        var (manifestText, manifestBom) = TextFiles.ReadUtf8(pkg.ManifestPath);
        long oldTotal = ManifestFile.ReadTotal(manifestText);
        long oldLayoutBytes = new FileInfo(pkg.LayoutPath).Length;
        long oldManifestBytes = new FileInfo(pkg.ManifestPath).Length;
        long entrySum = layout.SumOfSizes();
        bool totalIncludesMeta = oldTotal == entrySum + oldLayoutBytes + oldManifestBytes;

        var session = BackupSession.Create(backupBaseDir, pkg, plan.Target, plan.GenerateMips, mode);
        log(mode == BackupMode.None
            ? $"No backup: the original textures are deleted. Run log: {session.Dir}"
            : $"Backup folder: {session.Dir}");

        var done = new ConcurrentBag<Done>();
        var errors = new ConcurrentQueue<string>();
        string status = "completed";
        Exception? metaError = null;
        int processed = 0;
        int keptInOlder = 0;
        int total = plan.ToProcess.Count();

        void ProcessOne(TexturePlan item)
        {
            try
            {
                var fi = new FileInfo(item.FullPath);
                if (fi.Length != item.OldSize)
                {
                    throw new IOException("File changed since analysis.");
                }

                byte[] original = File.ReadAllBytes(item.FullPath);
                var tex = DdsTexture.Parse(original, original.LongLength);
                byte[] result = item.Action == PlanAction.StripMips
                    ? MipStripper.Strip(tex, original, plan.Target)
                    : Reencoder.Reencode(tex, original, plan.Target, plan.GenerateMips);

                Validate(result, plan.Target);

                long oldLayoutSize = item.OldSize;
                if (item.InLayout && layout.TryGetSize(item.RelPath, out long s))
                {
                    oldLayoutSize = s;
                }

                bool held = mode != BackupMode.None && originalsHeldElsewhere?.Contains(LayoutFile.Normalize(item.RelPath)) == true;
                session.ReplaceFile(pkg, item.FullPath, result, held);
                if (held)
                {
                    Interlocked.Increment(ref keptInOlder);
                }

                long fileTime = new FileInfo(item.FullPath).LastWriteTimeUtc.ToFileTimeUtc();
                done.Add(new Done(item.RelPath, oldLayoutSize, result.LongLength, fileTime, item.InLayout));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                errors.Enqueue($"{item.RelPath}: {ex.Message}");
                session.Journal($"error\t{item.RelPath}\t{ex.Message}");
            }

            int n = Interlocked.Increment(ref processed);
            if (n % 10 == 0 || n == total)
            {
                progress?.Report((n, total));
            }

            if (n % 100 == 0 || n == total)
            {
                log($"  {n}/{total} textures processed");
            }
        }

        try
        {
            // Path A is I/O bound, many in parallel.
            Parallel.ForEach(
                plan.ToProcess.Where(i => i.Action == PlanAction.StripMips),
                new ParallelOptions { MaxDegreeOfParallelism = Math.Max(2, Environment.ProcessorCount), CancellationToken = ct },
                ProcessOne);

            // Path B is CPU and memory heavy (8K textures decode to 256 MB). Few at a time.
            Parallel.ForEach(
                plan.ToProcess.Where(i => i.Action == PlanAction.Reencode).OrderByDescending(i => i.OldSize),
                new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 4, 1, 4), CancellationToken = ct },
                ProcessOne);
        }
        catch (OperationCanceledException)
        {
            status = "cancelled";
            log("Cancelled. Finishing layout.json for the files already replaced ...");
        }
        catch (Exception ex)
        {
            status = "failed";
            errors.Enqueue($"Unexpected error: {ex.Message}");
            log($"Unexpected error: {ex.Message}. Finishing layout.json for the files already replaced ...");
        }
        finally
        {
            // Always bring layout.json and manifest.json in line with what is on disk.
            try
            {
                long delta = 0;
                foreach (var d in done.Where(d => d.InLayout))
                {
                    layout.Update(d.RelPath, d.NewSize, d.FileTime);
                    delta += d.NewSize - d.OldLayoutSize;
                }

                byte[] newLayout = layout.Serialize();
                long newTotal = oldTotal + delta;
                if (totalIncludesMeta)
                {
                    newTotal += newLayout.LongLength - oldLayoutBytes;
                }

                byte[] newManifest = TextFiles.EncodeUtf8(ManifestFile.WithTotal(manifestText, newTotal), manifestBom);
                session.WriteMetaFile(pkg.LayoutPath, newLayout);
                session.WriteMetaFile(pkg.ManifestPath, newManifest);
            }
            catch (Exception ex)
            {
                // Textures are replaced, but layout.json doesn't match. Restore puts everything back.
                metaError = ex;
                status = "incomplete";
                errors.Enqueue($"layout.json / manifest.json could not be updated: {ex.Message}");
                session.Journal($"error\tlayout.json\t{ex.Message}");
                log($"ERROR: layout.json / manifest.json could not be updated: {ex.Message}");
            }

            session.Info.Status = status;
            session.Info.FinishedUtc = DateTime.UtcNow;
            session.Info.FilesReplaced = done.Count;
            session.Info.FilesKeptInOlderBackup = keptInOlder;
            session.Info.BytesBefore = done.Sum(d => d.OldLayoutSize);
            session.Info.BytesAfter = done.Sum(d => d.NewSize);
            session.Info.FinalLayoutSha256 = BackupSession.Sha256(pkg.LayoutPath);
            session.Save();
            session.CleanupTmp();
        }

        if (metaError is not null)
        {
            throw new UserException(
                $"{done.Count:N0} textures were replaced, but layout.json could not be updated ({metaError.Message}). " +
                "MSFS may not load FSLTL correctly like this. Please click \"Restore original\" to undo the run.");
        }

        return new RunResult(done.Count, errors.Count, session.Info.BytesBefore, session.Info.BytesAfter,
            session.Dir, status, errors.ToList());
    }

    /// <summary>
    /// Originals the restore chain of an already downscaled package holds. A new run on top of it doesn't need to
    /// back these files up again: restoring the chain brings back the originals anyway.
    /// Empty when the package isn't downscaled by this tool or has no restorable backup.
    /// </summary>
    public static HashSet<string> HeldByChain(PackageStatus status)
    {
        var held = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (status.Kind != PackageKind.DownscaledByTool)
        {
            return held;
        }

        foreach (var session in status.RestoreChain)
        {
            foreach (string rel in session.HeldPaths())
            {
                held.Add(LayoutFile.Normalize(rel));
            }
        }

        return held;
    }

    /// <summary>The new file must parse cleanly, be within target and have exactly the expected data length.</summary>
    private static void Validate(byte[] data, int target)
    {
        var tex = DdsTexture.Parse(data, data.LongLength);
        if (!tex.IsSupported)
        {
            throw new InvalidOperationException($"Result failed validation: {tex.UnsupportedReason}");
        }

        if (tex.MipCountCorrected)
        {
            throw new InvalidOperationException("Result failed validation: mip count mismatch.");
        }

        if (tex.LongSide > target)
        {
            throw new InvalidOperationException("Result failed validation: still larger than target.");
        }
    }
}
