using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using dotnetdoc.Creators;
using dotnetdoc.WpfLibrary;
using dotnetdoc.Writers.Markdown;
using FluentAssertions;
using Moq;
using NUnit.Framework;

namespace dotnetdoc.Test.Creators
{
	[TestFixture]
	[RequiresThread(ApartmentState.STA)]
	public sealed class ControlDocumentationCreatorTest
	{
		private const string RootDirectory = @"M:\documentation";

		private InMemoryFilesystem _filesystem;

		[SetUp]
		public void Setup()
		{
			_filesystem = new InMemoryFilesystem();
		}

		[Test]
		public void TestAddExampleImage()
		{
			var creator = Create<SomeButton>();
			var example = creator.AddExample("Stuff");
			example.Resize(32, 32);

			Render(creator);

			var screenshots = GetScreenshots();
			screenshots.Should().HaveCount(1, "because one screenshot should've been created");
			screenshots[0].Should().EndWith("Stuff.png");
		}

		[Test]
		public void TestAddImage()
		{
			var creator = Create<SomeButton>();
			var name = creator.AddImage(new BitmapImage(), "40%");
			name.Should().NotContain("%", "because special characters should've been stripped from the actual filename");
		}

		[Test]
		public void TestSamePixelsKeepOriginalPng()
		{
			var path = RenderPixel(PixelFormats.Bgr24, 42, 0, 0);
			var original = _filesystem.ReadAllBytes(path);

			RenderPixel(PixelFormats.Pbgra32, 42, 0, 0, 255);

			_filesystem.ReadAllBytes(path).Should().Equal(original);
		}

		[Test]
		public void TestChangedPixelReplacesPng()
		{
			var path = RenderPixel(PixelFormats.Pbgra32, 42, 0, 0, 255);
			var original = _filesystem.ReadAllBytes(path);

			RenderPixel(PixelFormats.Pbgra32, 43, 0, 0, 255);

			_filesystem.ReadAllBytes(path).Should().NotEqual(original);
		}

		[Test]
		public void TestInvalidPngIsReplaced()
		{
			var path = RenderPixel(PixelFormats.Pbgra32, 42, 0, 0, 255);
			var original = _filesystem.ReadAllBytes(path);
			_filesystem.WriteAllBytes(path, new byte[] { 1, 2, 3 });

			RenderPixel(PixelFormats.Pbgra32, 42, 0, 0, 255);

			_filesystem.ReadAllBytes(path).Should().Equal(original);
		}

		private string RenderPixel(PixelFormat format, params byte[] pixel)
		{
			var creator = Create<SomeButton>();
			var bitmap = BitmapSource.Create(1, 1, 96, 96, format, null, pixel, pixel.Length);
			var name = creator.AddImage(bitmap, "Pixel");
			Render(creator);
			return Path.Combine(RootDirectory, name);
		}

		private IReadOnlyList<string> GetScreenshots()
		{
			return _filesystem.EnumerateFiles(RootDirectory, "*.png", SearchOption.AllDirectories);
		}

		private void Render<T>(ControlDocumentationCreator<T> creator) where T : FrameworkElement, new()
		{
			var reader = new Mock<IAssemblyDocumentationReader>();
			var writer = new TypeDocumentationMarkdownWriter(reader.Object, typeof(T));
			creator.RenderTo(_filesystem, RootDirectory, writer);
		}

		private ControlDocumentationCreator<T> Create<T>() where T : FrameworkElement, new()
		{
			var dispatcher = new DispatcherMock();
			var resourceDictionary = new ResourceDictionary();
			return new ControlDocumentationCreator<T>(dispatcher,
			                                          resourceDictionary);
		}
	}
}
