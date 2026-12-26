using Allegory;
using Allegory.POCOs;
using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace Allegory.Test
{
    public class TestFileManipulation
    {
        [Fact]
        public void FindAuthors_PreservesExistingCameraModel()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);

            try
            {
                File.WriteAllText(
                    Path.Combine(tempDir, FileReadme.README_FILENAME),
                    "IMG_7842, Meg, iPhone 15 Pro Max");

                var readme = new FileReadme(tempDir);
                Assert.True(readme.ReadReadme());

                var files = new List<FileProcessResult>
                {
                    new FileProcessResult
                    {
                        FileName = "IMG_7842.JPG",
                        CameraModel = "Apple iPhone 16 Pro"
                    }
                };

                FileManipulation.FindAuthors(files, readme);

                Assert.Equal("Meg", files[0].Author);
                Assert.Equal("Apple iPhone 16 Pro", files[0].CameraModel);
            }
            finally
            {
                Directory.Delete(tempDir, true);
            }
        }

        [Fact]
        public void FindAuthors_UsesReadmeCameraModelWhenMissing()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);

            try
            {
                File.WriteAllText(
                    Path.Combine(tempDir, FileReadme.README_FILENAME),
                    "IMG_7842, Meg, iPhone 15 Pro Max");

                var readme = new FileReadme(tempDir);
                Assert.True(readme.ReadReadme());

                var files = new List<FileProcessResult>
                {
                    new FileProcessResult
                    {
                        FileName = "IMG_7842.JPG",
                        CameraModel = ""
                    }
                };

                FileManipulation.FindAuthors(files, readme);

                Assert.Equal("Meg", files[0].Author);
                Assert.Equal("iPhone 15 Pro Max", files[0].CameraModel);
            }
            finally
            {
                Directory.Delete(tempDir, true);
            }
        }
    }
}
