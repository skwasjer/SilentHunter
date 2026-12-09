using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using FluentAssertions.Specialized;
using SilentHunter.Testing.Extensions;
using SilentHunter.Testing.IO;

namespace SilentHunter.FileFormats.Sdl;

public class SdlFileTests
{
    private readonly SdlFile _sut = [];

    [Theory]
    [MemberData(nameof(TestCases))]
    public async Task Given_stream_with_items_when_loading_should_populate_sdl(Stream stream, params SoundInfo[] expectedSoundInfos)
    {
        // Act
        using (stream)
        {
            await _sut.LoadAsync(stream, TestContext.Current.CancellationToken);
        }

        // Assert
        _sut.Should().BeEquivalentTo([.. expectedSoundInfos]);
    }

    [Theory]
    [MemberData(nameof(TestCases))]
    public async Task Given_saved_items_when_loading_should_match(Stream stream, params SoundInfo[] expectedSoundInfos)
    {
        stream.Dispose(); // Don't need this.
        expectedSoundInfos.ToList().ForEach(si => _sut.Add(si));

        using (var ms = new MemoryStream())
        {
            await _sut.SaveAsync(ms, TestContext.Current.CancellationToken);
            _sut.Clear();
            ms.Position = 0;

            // Act
            await _sut.LoadAsync(ms, TestContext.Current.CancellationToken);
        }

        // Assert
        _sut.Should().BeEquivalentTo([.. expectedSoundInfos]);
    }

    [Fact]
    public async Task Given_sdl_file_already_has_items_when_loading_should_replace()
    {
        var existingSoundInfo = new SoundInfo();
        _sut.Add(new SoundInfo());

        // Act
        using (var ms = new MemoryStream())
        {
            await _sut.LoadAsync(ms, TestContext.Current.CancellationToken);
        }

        // Assert
        _sut.Should().NotContain(existingSoundInfo);
    }

    [Fact]
    public async Task Given_null_stream_when_loading_should_throw()
    {
        Stream? stream = null;

        // Act
        Func<Task> act = () => _sut.LoadAsync(stream!);

        // Assert
        await act.Should()
            .ThrowAsync<ArgumentNullException>()
            .WithParameterName(nameof(stream));
    }

    [Fact]
    public async Task Given_null_stream_when_saving_should_throw()
    {
        Stream? stream = null;

        // Act
        Func<Task> act = () => _sut.SaveAsync(stream!);

        // Assert
        await act.Should()
            .ThrowAsync<ArgumentNullException>()
            .WithParameterName(nameof(stream));
    }

    [Fact]
    public async Task Given_stream_is_not_readable_when_loading_should_throw()
    {
        Stream unreadableStreamMock = Substitute.For<Stream>();
        unreadableStreamMock.CanRead.Returns(false);

        // Act
        Func<Task> act = () => _sut.LoadAsync(unreadableStreamMock);

        // Assert
        await act.Should()
            .ThrowAsync<ArgumentException>()
            .WithMessage("The stream does not support reading.*")
            .WithParameterName("stream");
    }

    [Fact]
    public async Task Given_stream_is_not_writable_when_saving_should_throw()
    {
        Stream unwritableStreamMock = Substitute.For<Stream>();
        unwritableStreamMock.CanWrite.Returns(false);

        // Act
        Func<Task> act = () => _sut.SaveAsync(unwritableStreamMock);

        // Assert
        await act.Should()
            .ThrowAsync<ArgumentException>()
            .WithMessage("The stream does not support writing.*")
            .WithParameterName("stream");
    }

    [Theory]
    [MemberData(nameof(TestCasesWithInvalidData))]
    public async Task Given_invalid_data_when_reading_should_throw(SoundInfoTestCase testCase)
    {
        // Act
        Func<Task> act = () =>
        {
            using var ms = new MemoryStream(testCase.Data);
            return _sut.LoadAsync(ms);
        };

        // Assert
        ExceptionAssertions<SdlFileException> ex = await act.Should().ThrowAsync<SdlFileException>();
        ex.WithInnerExceptionExactly<SilentHunterParserException>()
            .WithMessage(testCase.ExpectedError);
        ex.Which.ItemIndex.Should().Be(testCase.ExpectedIndex);
        ex.Which.FileOffset.Should().Be(testCase.ExpectedOffset);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task LoadAsync_should_cancel_during_synchronous_read_without_wrapping_cancellation()
    {
        using Stream fixture = GetRequiredResourceStream(typeof(SdlFileTests).Assembly, typeof(SdlFileTests), "SdlWithOneItem.sdl");
        using var cancellationTokenSource = new CancellationTokenSource();
        using var stream = new CancellationAfterFirstIoStream(fixture.ToArray(), cancellationTokenSource);

        // Act
        Func<Task> action = () => _sut.LoadAsync(stream, cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task LoadAsync_should_cancel_when_the_last_item_read_completes()
    {
        using Stream fixture = GetRequiredResourceStream(typeof(SdlFileTests).Assembly, typeof(SdlFileTests), "SdlWithOneItem.sdl");
        using var cancellationTokenSource = new CancellationTokenSource();
        using var stream = new CancellationAtStreamEndStream(fixture.ToArray(), cancellationTokenSource);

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
        var existingSoundInfo = new SoundInfo { Name = "Existing" };
        _sut.Add(existingSoundInfo);
        using var stream = new MemoryStream();

        // Act
        Func<Task> action = () => _sut.LoadAsync(stream, cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
        _sut.Should().ContainSingle().Which.Should().BeSameAs(existingSoundInfo);
        stream.Position.Should().Be(0);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task SaveAsync_should_cancel_during_synchronous_write_without_wrapping_cancellation()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        using var stream = new CancellationAfterFirstIoStream(cancellationTokenSource, cancelOnSynchronousIo: true);
        _sut.Add(new SoundInfo { Name = "Ship.Cargo", WaveName = "sample.wav" });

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
        _sut.Add(new SoundInfo { Name = "Ship.Cargo", WaveName = "sample.wav" });

        // Act
        Func<Task> action = () => _sut.SaveAsync(stream, cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
        stream.Length.Should().Be(0);
    }

    [Fact]
    public async Task SaveAsync_should_not_flush_caller_stream_when_no_items_are_present()
    {
        using var stream = new FlushCountingStream();

        // Act
        await _sut.SaveAsync(stream, TestContext.Current.CancellationToken);

        // Assert
        stream.AsynchronousFlushCallCount.Should().Be(0);
    }

    [Fact]
    public async Task SaveAsync_should_preserve_fixture_bytes_after_cancellable_round_trip()
    {
        using Stream fixture = GetRequiredResourceStream(typeof(SdlFileTests).Assembly, typeof(SdlFileTests), "SdlWithOneItem.sdl");
        byte[] expectedBytes = fixture.ToArray();
        fixture.Position = 0;
        await _sut.LoadAsync(fixture, TestContext.Current.CancellationToken);
        using var output = new MemoryStream();

        // Act
        await _sut.SaveAsync(output, TestContext.Current.CancellationToken);

        // Assert
        output.ToArray().Should().Equal(expectedBytes);
    }

    [Fact]
    public void When_cloning_should_produce_copy()
    {
        var soundInfo = new SoundInfo
        {
            Category = SoundCategory.FxMain,
            Delay = 0,
            DopplerFactor = 0,
            Is3D = true,
            IsFolder = true,
            Loop = false,
            MaxRadius = 100,
            MinRadius = 10,
            Name = "Ship.Cargo",
            Pitch = 1,
            PitchVar = 0,
            Play = false,
            Priority = 1,
            Volume = 100F,
            VolumeVar = 0F,
            WaveName = "sample.wav"
        };

        // Act
        object cloned = soundInfo.Clone();

        // Assert
        cloned.Should()
            .BeOfType<SoundInfo>()
            .And.NotBeSameAs(soundInfo)
            .And.Be(soundInfo);
    }

    public static IEnumerable<object[]> TestCases()
    {
        Type thisType = typeof(SdlFileTests);
        Assembly thisAssembly = thisType.Assembly;

        yield return
        [
            GetRequiredResourceStream(thisAssembly, thisType, "SdlWithOneItem.sdl"),
            new SoundInfo
            {
                Category = SoundCategory.FxMain,
                Delay = 0,
                DopplerFactor = 0,
                Is3D = true,
                IsFolder = true,
                Loop = false,
                MaxRadius = 100,
                MinRadius = 10,
                Name = "Ship.Cargo",
                Pitch = 1,
                PitchVar = 0,
                Play = false,
                Priority = 1,
                Volume = 100F,
                VolumeVar = 0F,
                WaveName = "sample.wav"
            }
        ];

        yield return
        [
            GetRequiredResourceStream(thisAssembly, thisType, "SdlWithTwoItems.sdl"),
            new SoundInfo
            {
                Category = SoundCategory.FxMain,
                Delay = 0,
                DopplerFactor = 0,
                Is3D = true,
                IsFolder = true,
                Loop = false,
                MaxRadius = 100,
                MinRadius = 10,
                Name = "Air.Hurricane",
                Pitch = 1,
                PitchVar = 0,
                Play = false,
                Priority = 1,
                Volume = 99.9f,
                VolumeVar = 10,
                WaveName = "sample.wav"
            },
            new SoundInfo
            {
                Category = SoundCategory.Ambient,
                Delay = 15.1f,
                DopplerFactor = 8.3f,
                Is3D = true,
                IsFolder = false,
                Loop = true,
                MaxRadius = 51.1f,
                MinRadius = 8.2f,
                Name = "Animations.Multime01",
                Pitch = 1f,
                PitchVar = 1.7f,
                Play = true,
                Priority = 1,
                Volume = 94f,
                VolumeVar = 2.5f,
                WaveName = "anm_Crowd_01.wav"
            }
        ];

        yield return
        [
            // Only has S3D special header, and no items.
            GetRequiredResourceStream(thisAssembly, thisType, "SdlWithS3DHeader.sdl")
        ];
    }

    public static IEnumerable<object[]> TestCasesWithInvalidData()
    {
        static byte[] GetSoundInfo()
        {
            Type thisType = typeof(SdlFileTests);
            Assembly thisAssembly = thisType.Assembly;
            return GetRequiredResourceStream(thisAssembly, thisType, "SdlWithOneItem.sdl").ToArray();
        }

        byte[] testData = GetSoundInfo();

        yield return
        [
            new SoundInfoTestCase
            {
                Data =
                [
                    .. testData, 0, 1, 2, 3, 4, 5
                ],
                ExpectedError = "The file appears invalid. Unexpected size specifier encountered."
            }
        ];

        testData =
        [
            .. testData,
            // Valid size.
            0x10, 0x01, 0x0C, 0x01, 0x00, 0x00
        ];

        yield return
        [
            new SoundInfoTestCase
            {
                // Expect 'SoundInfo'
                Data =
                [
                    .. testData,
                    .. "NotSoundInfo\0"u8.ToArray()
                ],
                ExpectedError = "The file appears invalid. Unexpected item header encountered."
            }
        ];

        testData =
        [
            .. testData,
            .. "SoundInfo\0"u8.ToArray()
        ];

        yield return
        [
            new SoundInfoTestCase
            {
                // Expect 'Name' property
                Data =
                [
                    .. testData,
                    0, 1, 2, 3,
                    .. "NotN"u8.ToArray()
                ],
                ExpectedError = "The file appears invalid. Expected property 'Name' but encountered 'NotN'."
            }
        ];
    }

    [Fact]
    public void Items_yields_same_collection()
    {
        (_sut as ISilentHunterFile<SoundInfo>).Items.Should().BeSameAs(_sut);
    }

    private static Stream GetRequiredResourceStream(Assembly assembly, Type type, string resourceName)
    {
        return assembly.GetManifestResourceStream(type, resourceName)
         ?? throw new InvalidOperationException($"Embedded SDL test data '{resourceName}' was not found.");
    }
}

public class SoundInfoTestCase
{
    public byte[] Data { get; set; } = null!;
    public int ExpectedIndex { get; set; } = 1;
    public int ExpectedOffset { get; set; } = 274;
    public string ExpectedError { get; set; } = null!;

    public override string ToString()
    {
        return ExpectedError;
    }
}
