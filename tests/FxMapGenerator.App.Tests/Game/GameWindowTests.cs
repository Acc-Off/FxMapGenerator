using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using FxMapGenerator.App.Game;
using FxMapGenerator.Core.Capture;

namespace FxMapGenerator.App.Tests.Game;

public sealed class GameWindowTests
{
    /// <summary>
    /// PrintWindow as the capture uses it, on a small window of a known colour that shows for a moment in the corner of the
    /// screen without taking the focus (a window off the screen is not composed, so it would come out black; the game
    /// window is taken the same way while other windows cover it). Skipped without a desktop.
    /// The window is made per-monitor DPI aware, as the game's window is, so its size is in real pixels at any display
    /// scale; it is read with the thread's awareness as it was before (the test process, like the program, declares none).
    /// At a scale other than 100 % this shows that GameWindow reads real pixels: read as such a process reads on its own,
    /// the window would be smaller by the scale (at 125 %, 384 x 216).
    /// </summary>
    [SkippableFact]
    public void AWindowIsTakenWithItsDrawingAreaAsRgba()
    {
        Skip.IfNot(Environment.UserInteractive, "no desktop to create a window on");
        Frame? frame = null;
        (int, int)? size = null;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var before = SetThreadDpiAwarenessContext(PerMonitorAwareV2);
                using var form = new QuietForm
                {
                    FormBorderStyle = FormBorderStyle.None,
                    ShowInTaskbar = false,
                    StartPosition = FormStartPosition.Manual,
                    Location = new Point(8, 8),
                    // not below the smallest window Windows allows: 136 px wide at 100 %, wider by the scale for a DPI
                    // aware window (166 px at 125 %); 480 stays above it up to 350 %
                    ClientSize = new Size(480, 270),
                    BackColor = Color.FromArgb(30, 160, 90),
                };
                form.Show();                                 // the window is made here, per-monitor aware
                SetThreadDpiAwarenessContext(before);
                form.Refresh();
                // let it be drawn and composed before taking it
                for (int i = 0; i < 20; i++)
                {
                    Application.DoEvents();
                    Thread.Sleep(10);
                }
                size = GameWindow.ClientSizeOf(form.Handle);
                frame = GameWindow.CaptureWindow(form.Handle);
            }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        Assert.Null(error);
        Assert.Equal((480, 270), size);
        Assert.NotNull(frame);
        Assert.Equal((480, 270), (frame.Width, frame.Height));
        Assert.Equal((30, 160, 90), ((int, int, int))frame.Pixel(240, 135));
        Assert.Equal(255, frame.Rgba[(135 * 480 + 240) * 4 + 3]);
    }

    sealed class QuietForm : Form
    {
        protected override bool ShowWithoutActivation => true;
    }

    static readonly IntPtr PerMonitorAwareV2 = -4; // DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2

    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);

    [SkippableFact]
    public void WithoutTheGameThereIsNoWindow()
    {
        Skip.If(GameWindow.Find() != IntPtr.Zero, "FiveM is running on this PC");
        Assert.Null(GameWindow.Instance.ClientSize());
        Assert.Null(GameWindow.Instance.Capture());
    }
}
