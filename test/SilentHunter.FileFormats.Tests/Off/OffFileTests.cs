using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using SilentHunter.Testing.IO;

namespace SilentHunter.FileFormats.Off;

public class OffFileTests
{
    private static readonly OffCharacter OffFileSingleChar = new() { Character = 'A', BoundingBox = new Rectangle(0, 0, 16, 14) };
    private static readonly byte[] OffFileSingleCharData =
    [
        // Header
        .. BitConverter.GetBytes(1), // character count
        .. BitConverter.GetBytes(2), // x spacing
        .. BitConverter.GetBytes(4), // y spacing
            // Char starts here
        (byte)'A', // character
        .. BitConverter.GetBytes(0), // x offset
        .. BitConverter.GetBytes(0), // y offset
        .. BitConverter.GetBytes(16), // width
        .. BitConverter.GetBytes(14), // height
    ];

    private readonly OffFile _sut = [];

    [Fact]
    public void Items_yields_same_collection()
    {
        (_sut as ISilentHunterFile<OffCharacter>).Items.Should().BeSameAs(_sut);
    }

    [Fact]
    public async Task LoadAsync_should_clear_items_before_loading()
    {
        var ch = new OffCharacter();
        _sut.Add(ch);

        // Act
        using var ms = new MemoryStream(OffFileSingleCharData);
        await _sut.LoadAsync(ms, TestContext.Current.CancellationToken);

        // Assert
        _sut.Should()
            .ContainSingle()
            .Which.Should()
            .NotBeSameAs(ch)
            .And.BeEquivalentTo(OffFileSingleChar);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task LoadAsync_should_cancel_during_read_without_wrapping_cancellation()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        using var stream = new CancellationAfterFirstIoStream(OffFileSingleCharData, cancellationTokenSource);

        // Act
        Func<Task> action = () => _sut.LoadAsync(stream, cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task LoadAsync_should_cancel_during_empty_header_read_without_clearing_items()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        using var stream = new CancellationAfterFirstIoStream(new byte[12], cancellationTokenSource);
        var existingCharacter = new OffCharacter { Character = 'B' };
        _sut.Add(existingCharacter);

        // Act
        Func<Task> action = () => _sut.LoadAsync(stream, cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
        _sut.Should().ContainSingle().Which.Should().BeSameAs(existingCharacter);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task LoadAsync_should_cancel_when_the_last_character_read_completes()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        using var stream = new CancellationAtStreamEndStream(OffFileSingleCharData, cancellationTokenSource);

        // Act
        Func<Task> action = () => _sut.LoadAsync(stream, cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task LoadAsync_should_honor_pre_cancelled_token_without_clearing_items()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        var existingCharacter = new OffCharacter { Character = 'B' };
        _sut.Add(existingCharacter);
        using var stream = new MemoryStream(OffFileSingleCharData);

        // Act
        Func<Task> action = () => _sut.LoadAsync(stream, cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
        _sut.Should().ContainSingle().Which.Should().BeSameAs(existingCharacter);
        stream.Position.Should().Be(0);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task SaveAsync_should_cancel_during_synchronous_write_without_wrapping_cancellation()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        using var stream = new CancellationAfterFirstIoStream(cancellationTokenSource, cancelOnSynchronousIo: true);
        _sut.Add(OffFileSingleChar);

        // Act
        Func<Task> action = () => _sut.SaveAsync(stream, cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task SaveAsync_should_honor_pre_cancelled_token_without_writing()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        using var stream = new MemoryStream();
        _sut.Add(OffFileSingleChar);

        // Act
        Func<Task> action = () => _sut.SaveAsync(stream, cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
        stream.Length.Should().Be(0);
    }

    [Fact]
    public async Task SaveAsync_should_preserve_fixture_bytes_and_round_trip_with_cancellation_support()
    {
        using var stream = new MemoryStream();
        _sut.CharacterSpacing = new Point(2, 4);
        _sut.Add(OffFileSingleChar);

        // Act
        await _sut.SaveAsync(stream, TestContext.Current.CancellationToken);

        // Assert
        stream.ToArray().Should().Equal(OffFileSingleCharData);
        stream.Position = 0;
        var loadedFile = new OffFile();
        // Act
        await loadedFile.LoadAsync(stream, TestContext.Current.CancellationToken);

        // Assert
        loadedFile.CharacterSpacing.Should().Be(new Point(2, 4));
        loadedFile.Should().ContainSingle().Which.Should().BeEquivalentTo(OffFileSingleChar);
    }
}
