using Allegory;
using System;
using System.IO;
using Xunit;

namespace Allegory.Test
{
    public class TestFileReadme
    {
        [Fact]
        public void ReadReadme_ReadsCameraModelFromThirdColumn()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);

            try
            {
                File.WriteAllText(
                    Path.Combine(tempDir, FileReadme.README_FILENAME),
                    "IMG_6955, Joe, iPhone 15 Pro");

                var readme = new FileReadme(tempDir);

                Assert.True(readme.ReadReadme());
                Assert.Equal("Joe", readme.SearchFilterReturnName("IMG_6955.jpg"));
                Assert.Contains(readme.GetRows(), row =>
                    row.Filter == "IMG_6955" &&
                    row.Name == "Joe" &&
                    row.CameraModel == "iPhone 15 Pro");
            }
            finally
            {
                Directory.Delete(tempDir, true);
            }
        }

        [Fact]
        public void ReadReadme_SupportsRowsWithoutCameraModel()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);

            try
            {
                File.WriteAllText(
                    Path.Combine(tempDir, FileReadme.README_FILENAME),
                    "DSC07898, Jane");

                var readme = new FileReadme(tempDir);

                Assert.True(readme.ReadReadme());
                Assert.Contains(readme.GetRows(), row =>
                    row.Filter == "DSC07898" &&
                    row.Name == "Jane" &&
                    row.CameraModel == string.Empty);
            }
            finally
            {
                Directory.Delete(tempDir, true);
            }
        }
    }
}
