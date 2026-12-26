using System;
using MetadataExtractor;
using MetadataExtractor.Formats.QuickTime;
using System.Collections.Generic; // Added for List
using System.Linq; // Added for Where and FirstOrDefault
using System.Text.RegularExpressions;

namespace Allegory
{
    public static class FileMOV
    {
        /// <summary>
        /// Maximum difference between camera sequence numbers that may be treated as a nearby anchor.
        /// </summary>
        private static readonly int MaximumSequenceDistance = 15;

        /// <summary>
        /// Processes a MOV file and returns a FileProcessResult.
        /// This is a basic stub; you can add metadata extraction as needed.
        /// </summary>
        public static POCOs.FileProcessResult ProcessMovFile(string filePath)
        {
            var result = new POCOs.FileProcessResult
            {
                FilePath = filePath,
                FileName = System.IO.Path.GetFileName(filePath),
                Status = "NoExif"
            };

            try
            {
                FileInfo fileInfo = new FileInfo(filePath);
                result.FileCreated = fileInfo.CreationTime; // generally not interesting
                result.FileModified = fileInfo.LastWriteTime;

                // Try to extract QuickTime creation date from MOV metadata
                var directories = MetadataExtractor.ImageMetadataReader.ReadMetadata(filePath);
                var quickTimeDir = directories.OfType<MetadataExtractor.Formats.QuickTime.QuickTimeMovieHeaderDirectory>().FirstOrDefault();
                DateTime? creationDate = quickTimeDir != null
                    ? quickTimeDir.GetDateTime(MetadataExtractor.Formats.QuickTime.QuickTimeMovieHeaderDirectory.TagCreated)
                    : null;
                if (creationDate != null)
                {
                    // QuickTime dates should be UTC per specification, but many cameras store local time
                    if (creationDate.Value.Kind == DateTimeKind.Utc)
                    {
                        result.DateTaken = creationDate.Value.ToLocalTime();
                    }
                    else if (creationDate.Value.Kind == DateTimeKind.Unspecified)
                    {
                        // This seems to work most of the time (ai didn't figure this out)
                        result.DateTaken = creationDate.Value.ToLocalTime();
                    }
                    else
                    {
                        // If not marked as UTC, assume it's already local time (camera stored incorrectly)
                        result.DateTaken = DateTime.SpecifyKind(creationDate.Value, DateTimeKind.Local);
                    }
                    result.Status = "Exif";
                    result.DateTakenSource = "QuickTime";
                    result.SelectedDateReason = "QuickTime metadata";
                    result.MovMetadataDate = result.DateTaken;
                }
                else
                {
                    result.DateTakenSource = result.FileCreated < result.FileModified ? "FileCreated" : "FileModified";
                    result.SelectedDateReason = "Older filesystem created/modified timestamp";
                }
            }
            catch (Exception ex)
            {
                result.Status = "Error";
                result.ErrorMessage = ex.Message;
                result.DateTakenSource = "Error";
                result.SelectedDateReason = "Date extraction failed";
            }
            return result;
        }

        /// <summary>
        /// Updates MOV files' DateTaken by finding matching JPEG files with the same base name.
        /// For example, IMG_1234.MOV would look for IMG_1234.JPG or IMG_1234.JPEG
        /// </summary>
        /// <param name="files">List of FileProcessResult objects to process</param>
        public static void UpdateMovDatesFromJpeg(List<POCOs.FileProcessResult> files)
        {
            // Get all MOV files
            var movFiles = files.Where(f => 
                System.IO.Path.GetExtension(f.FileName).Equals(".mov", StringComparison.OrdinalIgnoreCase));

            foreach (var movFile in movFiles)
            {
                // Get base name without extension
                string baseName = System.IO.Path.GetFileNameWithoutExtension(movFile.FileName);
                
                // Look for matching JPEG file
                // TODO: add support for HEIC files?
                var matchingJpeg = files.FirstOrDefault(f => 
                    (System.IO.Path.GetExtension(f.FileName).Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
                     System.IO.Path.GetExtension(f.FileName).Equals(".jpeg", StringComparison.OrdinalIgnoreCase)) &&
                    System.IO.Path.GetFileNameWithoutExtension(f.FileName).Equals(baseName, StringComparison.OrdinalIgnoreCase));

                // If matching JPEG found and it has DateTaken, copy it
                if (matchingJpeg != null && matchingJpeg.DateTaken.HasValue)
                {
                    movFile.DateTaken = matchingJpeg.DateTaken;
                    movFile.Status = "Jpeg";
                    movFile.DateTakenSource = "MatchingJpeg";
                    movFile.SelectedDateReason = "Exact base-name JPEG match";
                    if (string.IsNullOrWhiteSpace(movFile.CameraModel))
                    {
                        movFile.CameraModel = matchingJpeg.CameraModel;
                    }
                }
            }
        }

        /// <summary>
        /// Adds the nearest image with a camera sequence number and EXIF date.
        /// This is diagnostic context only; it does not change the current sort date.
        /// </summary>
        public static void UpdateSequenceAnchors(List<POCOs.FileProcessResult> files)
        {
            var imageFiles = files.Where(f =>
                f.DateTaken.HasValue &&
                (f.FileName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                 f.FileName.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase) ||
                 f.FileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                 f.FileName.EndsWith(".heic", StringComparison.OrdinalIgnoreCase)))
                .ToList();

            foreach (var file in files)
            {
                bool isMov = file.FileName.EndsWith(".mov", StringComparison.OrdinalIgnoreCase);
                bool isSimilarMovie = file.Status == "Similar" &&
                    (file.FileName.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) ||
                     file.FileName.EndsWith(".mov", StringComparison.OrdinalIgnoreCase));

                if (!TryGetSequence(file.FileName, out string prefix, out long sequence))
                    continue;

                POCOs.FileProcessResult? anchor = null;
                long smallestDistance = long.MaxValue;

                foreach (var candidate in imageFiles)
                {
                    if (candidate == file)
                        continue;
                    if (!TryGetSequence(candidate.FileName, out string candidatePrefix, out long candidateSequence))
                        continue;
                    if (!prefix.Equals(candidatePrefix, StringComparison.OrdinalIgnoreCase))
                        continue;

                    long distance = Math.Abs(sequence - candidateSequence);
                    if (distance > MaximumSequenceDistance)
                        continue;
                    if (distance < smallestDistance)
                    {
                        smallestDistance = distance;
                        anchor = candidate;
                    }
                }

                if (anchor?.DateTaken == null)
                    continue;

                file.SequenceAnchorDate = anchor.DateTaken;
                file.SequenceAnchorFile = anchor.FileName;

                DateTime compareDate = file.MovMetadataDate ?? file.DateTaken ?? file.BestDate;
                file.DateConflict = Math.Abs((compareDate - anchor.DateTaken.Value).TotalHours) > 24;

                if (file.DateConflict && (isMov || isSimilarMovie))
                {
                    TryGetSequence(anchor.FileName, out _, out long anchorSequence);
                    long sequenceDifference = sequence - anchorSequence;
                    DateTime inferredDate = anchor.DateTaken.Value.AddSeconds(sequenceDifference);

                    file.DateTaken = inferredDate;
                    file.DateTakenSource = "SequenceAnchor";
                    file.SelectedDateReason =
                        $"Conflict resolved using nearest sequence anchor {anchor.FileName}";
                }
            }
        }

        private static bool TryGetSequence(string fileName, out string prefix, out long sequence)
        {
            prefix = string.Empty;
            sequence = 0;

            string name = Path.GetFileNameWithoutExtension(fileName);
            var match = Regex.Match(name, @"^(.*?[^0-9])[_-]?([0-9]+)$", RegexOptions.IgnoreCase);
            if (!match.Success)
                return false;

            prefix = match.Groups[1].Value;
            return long.TryParse(match.Groups[2].Value, out sequence);
        }
    }
} 