using System;
using ImageMagick;

namespace Allegory
{
    public static class FileJPEG
    {
        public static POCOs.FileProcessResult ProcessJpegFile(string filePath, bool suppressPrintMessageOfGood = false)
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
                result.FileCreated = fileInfo.CreationTime;
                result.FileModified = fileInfo.LastWriteTime;

                ReadExifData(filePath, out DateTime? dateTaken, out string cameraModel);
                result.DateTaken = dateTaken;
                result.CameraModel = cameraModel;

                if (dateTaken.HasValue)
                {
                    result.Status = "Exif";
                    result.DateTakenSource = "Exif";
                    result.SelectedDateReason = "EXIF DateTimeOriginal";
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
        /// Gets the DateTaken from EXIF data using MagickImage
        /// </summary>
        public static DateTime? GetDateTakenWithMagick(string filePath)
        {
            ReadExifData(filePath, out DateTime? dateTaken, out _);
            return dateTaken;
        }

        private static void ReadExifData(string filePath, out DateTime? dateTaken, out string cameraModel)
        {
            dateTaken = null;
            cameraModel = string.Empty;

            try
            {
                using (var image = new MagickImage(filePath))
                {
                    var exifProfile = image.GetExifProfile();
                    if (exifProfile == null)
                    {
                        return;
                    }

                    var cameraModelValue = exifProfile.GetValue(ExifTag.Model);
                    if (cameraModelValue != null && !string.IsNullOrWhiteSpace(cameraModelValue.Value))
                    {
                        cameraModel = cameraModelValue.Value.Trim();
                    }

                    // Try DateTimeOriginal first (when photo was taken)
                    var dateTakenValue = exifProfile.GetValue(ExifTag.DateTimeOriginal);
                    if (dateTakenValue != null && !string.IsNullOrWhiteSpace(dateTakenValue.Value))
                    {
                        string dateTakenString = dateTakenValue.Value;
                        if (DateTime.TryParseExact(dateTakenString, "yyyy:MM:dd HH:mm:ss", null, 
                            System.Globalization.DateTimeStyles.None, out DateTime parsedDate))
                        {
                            dateTaken = parsedDate;
                            return;
                        }
                    }

                    // Fall back to DateTime (when image was last modified)
                    dateTakenValue = exifProfile.GetValue(ExifTag.DateTime);
                    if (dateTakenValue != null && !string.IsNullOrWhiteSpace(dateTakenValue.Value))
                    {
                        string dateTakenString = dateTakenValue.Value;
                        if (DateTime.TryParseExact(dateTakenString, "yyyy:MM:dd HH:mm:ss", null,
                            System.Globalization.DateTimeStyles.None, out DateTime parsedDate))
                        {
                            dateTaken = parsedDate;
                            return;
                        }
                    }

                    // Fall back to DateTimeDigitized (when image was digitized)
                    dateTakenValue = exifProfile.GetValue(ExifTag.DateTimeDigitized);
                    if (dateTakenValue != null && !string.IsNullOrWhiteSpace(dateTakenValue.Value))
                    {
                        string dateTakenString = dateTakenValue.Value;
                        if (DateTime.TryParseExact(dateTakenString, "yyyy:MM:dd HH:mm:ss", null,
                            System.Globalization.DateTimeStyles.None, out DateTime parsedDate))
                        {
                            dateTaken = parsedDate;
                            return;
                        }
                    }
                }
            }
            catch (Exception)
            {
                // If any error occurs reading EXIF data, return empty defaults.
            }
        }
    }
}