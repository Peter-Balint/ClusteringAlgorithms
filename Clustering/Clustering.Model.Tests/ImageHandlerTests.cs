using Clustering.Model.DataRepresentation;
using System.IO;
using System.Runtime.ExceptionServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Clustering.Model.Tests;

public class ImageHandlerTests
{
    [Fact]
    public void NewHandler_HasNoImageOrDimensions()
    {
        var handler = new ImageHandler();
        Assert.Null(handler.ImageSource);
        Assert.Equal(0, handler.ImageWidth);
        Assert.Equal(0, handler.ImageHeight);
    }

    [Fact]
    public void LoadImage_ConvertsPixelsAndPopulatesCloudInPixelOrder()
    {
        RunSta(() =>
        {
            var path = Path.Combine(Path.GetTempPath(), $"clustering-test-{Guid.NewGuid()}.png");
            try
            {
                // BGRA input also exercises conversion to RGB24.
                var bitmap = BitmapSource.Create(2, 1, 96, 96, PixelFormats.Bgra32, null,
                    new byte[] { 0, 0, 0, 255, 255, 255, 255, 255 }, 8);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using (var stream = File.Create(path)) encoder.Save(stream);

                var model = new MainModel();
                model.ParameterSet.DisplayMode = DisplayMode.Image;
                model.Initialize();
                var events = 0;
                model.ImageHandler.InitialImageLoaded += (_, _) => events++;
                model.LoadImage(path);

                Assert.Equal(1, events);
                Assert.Equal(2, model.ImageHandler.ImageWidth);
                Assert.Equal(1, model.ImageHandler.ImageHeight);
                Assert.Equal(PixelFormats.Rgb24, model.ImageHandler.ImageSource!.Format);
                var points = model.GetAllPoints().ToArray();
                Assert.Equal(2, points.Length);
                Assert.All(points, point => Assert.IsType<LabColorPoint>(point));
                Assert.Equal(0, points[0].GetCoordinateAt(0), 3);
                Assert.Equal(100, points[1].GetCoordinateAt(0), 1);
            }
            finally
            {
                File.Delete(path);
            }
        });
    }

    private static void RunSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception exception) { failure = exception; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(15)), "Image test did not finish in time.");
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
