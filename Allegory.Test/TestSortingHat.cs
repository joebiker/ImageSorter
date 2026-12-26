using Allegory;
using Xunit;

namespace Allegory.Test
{
    public class TestSortingHat
    {
        [Fact]
        public void BuildAuthorGroupsFromFileMetadata_SplitsByCameraModel()
        {
            var input = new (string FileName, string CameraModel)[]
            {
                ("IMG_1001.JPG", "iPhone 13 Pro"),
                ("IMG_1002.JPG", "iPhone 13 Pro"),
                ("IMG_1003.JPG", "iPhone 16 Pro"),
                ("IMG_1004.JPG", "iPhone 16 Pro")
            };

            var groups = SortingHat.BuildAuthorGroupsFromFileMetadata(input);

            Assert.Equal(2, groups.Length);
            Assert.Equal("IMG_1001.JPG", groups[0].FirstFileName);
            Assert.Equal("iPhone 13 Pro", groups[0].CameraModel);
            Assert.Equal("IMG_1003.JPG", groups[1].FirstFileName);
            Assert.Equal("iPhone 16 Pro", groups[1].CameraModel);
        }

        [Fact]
        public void BuildAuthorGroupsFromFileMetadata_NormalizesCopySuffixes()
        {
            var input = new (string FileName, string CameraModel)[]
            {
                ("20260801_090911.jpg", "Galaxy S23 Ultra"),
                ("20260801_090911(0).jpg", "Galaxy S23 Ultra"),
                ("20260801_090912.jpg", "Galaxy S23 Ultra")
            };

            var groups = SortingHat.BuildAuthorGroupsFromFileMetadata(input);

            Assert.Single(groups);
            Assert.Equal("20260801_090911.jpg", groups[0].FirstFileName);
            Assert.Equal("Galaxy S23 Ultra", groups[0].CameraModel);
        }

        [Fact]
        public void BuildAuthorGroupsFromFileMetadata_UsesAuthorNameWhenCameraModelUnknown()
        {
            var input = new (string FileName, string CameraModel)[]
            {
                ("IMG_5093.JPG", "Unknown"),
                ("IMG_7878.JPG", "Unknown")
            };

            var groups = SortingHat.BuildAuthorGroupsFromFileMetadata(input);

            Assert.Equal(2, groups.Length);
            Assert.Equal("Author1", groups[0].CameraName);
            Assert.Equal("Author2", groups[1].CameraName);
            Assert.Equal("Unknown", groups[0].CameraModel);
            Assert.Equal("Unknown", groups[1].CameraModel);
        }
    }
}
