namespace SilentHunter.FileFormats.Extensions;

public class ListExtensionsTests
{
    [Fact]
    public void IndexOf_should_return_first_matching_index()
    {
        var list = new List<int> { 2, 4, 6, 4 };

        // Act
        int index = list.IndexOf(value => value == 4);

        // Assert
        index.Should().Be(1);
    }

    [Fact]
    public void IndexOf_should_return_minus_one_when_no_item_matches()
    {
        var list = new List<int> { 2, 4, 6 };

        // Act
        int index = list.IndexOf(value => value == 8);

        // Assert
        index.Should().Be(-1);
    }
}
