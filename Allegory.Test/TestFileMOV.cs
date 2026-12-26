using Allegory.POCOs;
using Xunit;

namespace Allegory.Test
{
    public class TestFileMOV
    {
        [Fact]
        public void UpdateSequenceAnchors_UsesNearestImageForConflictingMovDate()
        {
            var files = new List<FileProcessResult>
            {
                new FileProcessResult
                {
                    FileName = "IMG_6888.MOV",
                    Status = "Exif",
                    DateTaken = new DateTime(2026, 8, 14, 8, 40, 19),
                    MovMetadataDate = new DateTime(2026, 8, 14, 8, 40, 19),
                    DateTakenSource = "QuickTime",
                    FileCreated = new DateTime(2026, 12, 20, 7, 49, 57),
                    FileModified = new DateTime(2026, 8, 14, 8, 40, 22)
                },
                new FileProcessResult
                {
                    FileName = "IMG_6889.JPEG",
                    Status = "Exif",
                    DateTaken = new DateTime(2026, 8, 3, 14, 36, 14),
                    FileCreated = new DateTime(2026, 12, 20, 7, 49, 57),
                    FileModified = new DateTime(2026, 11, 16, 16, 38, 44)
                }
            };

            FileMOV.UpdateSequenceAnchors(files);

            Assert.True(files[0].DateConflict);
            Assert.Equal("IMG_6889.JPEG", files[0].SequenceAnchorFile);
            Assert.Equal(new DateTime(2026, 8, 3, 14, 36, 13), files[0].DateTaken);
            Assert.Equal("SequenceAnchor", files[0].DateTakenSource);
        }

        [Fact]
        public void UpdateSequenceAnchors_DoesNotResolveWithoutNearbyAnchor()
        {
            var files = new List<FileProcessResult>
            {
                new FileProcessResult
                {
                    FileName = "IMG_6888.MOV",
                    Status = "Exif",
                    DateTaken = new DateTime(2026, 8, 14, 8, 40, 19),
                    MovMetadataDate = new DateTime(2026, 8, 14, 8, 40, 19),
                    DateTakenSource = "QuickTime",
                    FileCreated = new DateTime(2026, 12, 20, 7, 49, 57),
                    FileModified = new DateTime(2026, 8, 14, 8, 40, 22)
                },
                new FileProcessResult
                {
                    FileName = "IMG_6920.JPEG",
                    Status = "Exif",
                    DateTaken = new DateTime(2026, 8, 3, 14, 36, 14),
                    FileCreated = new DateTime(2026, 12, 20, 7, 49, 57),
                    FileModified = new DateTime(2026, 11, 16, 16, 38, 44)
                }
            };

            FileMOV.UpdateSequenceAnchors(files);

            Assert.False(files[0].DateConflict);
            Assert.Equal(new DateTime(2026, 8, 14, 8, 40, 19), files[0].DateTaken);
            Assert.Equal("QuickTime", files[0].DateTakenSource);
        }
    }
}
