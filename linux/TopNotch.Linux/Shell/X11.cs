using System.Runtime.InteropServices;
using System.Text;

namespace TopNotch.Shell
{
    /// <summary>The X11 calls that Avalonia has no setting for. Uses its own connection to the display.</summary>
    internal sealed partial class X11 : IDisposable
    {
        private const nuint CwOverrideRedirect = 1 << 9;
        private const int ShapeInput = 2, ShapeSet = 0, PropReplace = 0;
        private readonly IntPtr _display;
        private readonly nuint _window, _root;
        private nuint _high, _low;

        public X11(IntPtr window)
        {
            _window = (nuint)window;
            _display = XOpenDisplay(null);
            if (_display == IntPtr.Zero) throw new InvalidOperationException("Cannot connect to the X11 display.");
            _root = XDefaultRootWindow(_display);
        }

        /// <summary>
        /// The window manager then leaves the window alone: it may cover the top bar, it stays above other windows and
        /// it never takes the keyboard. Call this before the window is shown.
        /// </summary>
        public void SkipWindowManager()
        {
            var a = new SetWindowAttributes { OverrideRedirect = 1 };
            XChangeWindowAttributes(_display, _window, CwOverrideRedirect, ref a);
            XSync(_display, 0);
        }

        /// <summary>Only this part, in pixels, gets the mouse. Clicks elsewhere reach the app below. An empty part lets everything through.</summary>
        public void TakeMouseOnlyIn(PixelRect part)
        {
            var r = new ShapeRectangle { X = (short)part.X, Y = (short)part.Y, Width = (ushort)part.Width, Height = (ushort)part.Height };
            XShapeCombineRectangles(_display, _window, ShapeInput, 0, 0, ref r, part.Width > 0 && part.Height > 0 ? 1 : 0, ShapeSet, 0);
            XSync(_display, 0);
        }

        public void Raise() { XRaiseWindow(_display, _window); XFlush(_display); }

        /// <summary>On Wayland this follows the mouse only while it is over an X11 window, such as the notch.</summary>
        public PixelPoint? Cursor() => XQueryPointer(_display, _root, out _, out _, out var x, out var y, out _, out _, out _) != 0 ? new PixelPoint(x, y) : null;

        /// <summary>
        /// Avalonia calls the mouse gone as soon as the button under it is rebuilt, for example after a click in the
        /// settings. The X server knows better. Over a Wayland app it reports no window at all.
        /// </summary>
        public bool MouseIsOver() => XQueryPointer(_display, _root, out _, out var over, out _, out _, out _, out _, out _) != 0 && over == _window;

        // ---- full-screen apps ----

        /// <summary>
        /// GNOME does not tell apps about full-screen windows, and X11 cannot see Wayland windows at all. But GNOME puts
        /// a dock below normal windows while something is full screen. So two invisible windows of 1 pixel wait on this
        /// screen, a dock and a normal one, and their order gives the answer.
        /// </summary>
        public void WatchFullScreen(PixelPoint at)
        {
            foreach (var old in new[] { _high, _low }) if (old != 0) XDestroyWindow(_display, old);
            _low = Probe(at, "_NET_WM_WINDOW_TYPE_UTILITY");
            _high = Probe(at, "_NET_WM_WINDOW_TYPE_DOCK");
            XSync(_display, 0);
        }

        public bool FullScreenAppRunning()
        {
            if (_high == 0) return false;
            var order = Numbers(_root, "_NET_CLIENT_LIST_STACKING"); // lowest first
            int high = Array.IndexOf(order, _high), low = Array.IndexOf(order, _low);
            return high >= 0 && low >= 0 && high < low;
        }

        private nuint Probe(PixelPoint at, string type)
        {
            var w = XCreateSimpleWindow(_display, _root, at.X, at.Y, 1, 1, 0, 0, 0);
            Put(w, "_NET_WM_WINDOW_TYPE", "ATOM", Atom(type));
            Put(w, "_NET_WM_STATE", "ATOM", Atom("_NET_WM_STATE_SKIP_TASKBAR"), Atom("_NET_WM_STATE_SKIP_PAGER"), Atom("_NET_WM_STATE_STICKY"));
            Put(w, "_NET_WM_WINDOW_OPACITY", "CARDINAL", 0);
            Put(w, "_NET_WM_USER_TIME", "CARDINAL", 0); // never take the focus
            Put(w, "_MOTIF_WM_HINTS", "_MOTIF_WM_HINTS", 2, 0, 0, 0, 0); // no title bar
            Put(w, "WM_HINTS", "WM_HINTS", 1, 0, 0, 0, 0, 0, 0, 0, 0); // no keyboard input
            Put(w, "WM_NORMAL_HINTS", "WM_SIZE_HINTS", 1 | 4 | 16 | 32, (nuint)at.X, (nuint)at.Y, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0); // keep this place and size
            XStoreName(_display, w, "TopNotch helper");
            var nothing = new ShapeRectangle();
            XShapeCombineRectangles(_display, w, ShapeInput, 0, 0, ref nothing, 0, ShapeSet, 0);
            XMapWindow(_display, w);
            return w;
        }

        // ---- windows of other apps ----

        public sealed record AppWindow(nuint Id, int Pid, string Title);

        public List<AppWindow> Windows() => Numbers(_root, "_NET_CLIENT_LIST").Where(w => w != _high && w != _low)
            .Select(w => new AppWindow(w, (int)Numbers(w, "_NET_WM_PID").FirstOrDefault(), Title(w))).ToList();

        /// <summary>Old programs set only the second one.</summary>
        private string Title(nuint w) => Encoding.UTF8.GetString(Bytes(w, "_NET_WM_NAME") is { Length: > 0 } name ? name : Bytes(w, "WM_NAME"));

        public void Activate(nuint window)
        {
            var e = new ClientMessage { Type = 33, Window = window, MessageType = Atom("_NET_ACTIVE_WINDOW"), Format = 32, Data0 = 2 }; // 2: asked for by the user
            XSendEvent(_display, _root, 0, (1 << 19) | (1 << 20), ref e);
            XFlush(_display);
        }

        // ---- clipboard ----

        /// <summary>Calls back, on another thread, each time any app copies something. GNOME passes on copies from Wayland apps.</summary>
        public static void WatchClipboard(Action changed)
        {
            new Thread(() =>
            {
                var display = XOpenDisplay(null);
                if (display == IntPtr.Zero) return;
                XFixesSelectSelectionInput(display, XDefaultRootWindow(display), XInternAtom(display, "CLIPBOARD", 0), 1);
                var e = Marshal.AllocHGlobal(256); // an XEvent has 192 bytes
                while (true) { XNextEvent(display, e); changed(); }
            }) { IsBackground = true, Name = "Clipboard" }.Start();
        }

        public void Dispose() => XCloseDisplay(_display);

        // ---- helpers ----

        private nuint Atom(string name) => XInternAtom(_display, name, 0);
        private void Put(nuint w, string property, string type, params nuint[] values) => XChangeProperty(_display, w, Atom(property), Atom(type), 32, PropReplace, values, values.Length);

        private nuint[] Numbers(nuint w, string property) => Read(w, property, 32, (p, n) => { var a = new nuint[n]; for (var i = 0; i < n; i++) a[i] = (nuint)Marshal.ReadIntPtr(p, i * IntPtr.Size); return a; }) ?? [];
        private byte[] Bytes(nuint w, string property) => Read(w, property, 8, (p, n) => { var a = new byte[n]; Marshal.Copy(p, a, 0, n); return a; }) ?? [];

        private T Read<T>(nuint w, string property, int format, Func<IntPtr, int, T> convert) where T : class
        {
            if (XGetWindowProperty(_display, w, Atom(property), 0, 4096, 0, 0, out _, out var real, out var count, out _, out var data) != 0 || data == IntPtr.Zero) return null;
            try { return real == format ? convert(data, (int)count) : null; }
            finally { XFree(data); }
        }

        [StructLayout(LayoutKind.Sequential)] private struct ShapeRectangle { public short X, Y; public ushort Width, Height; }

        /// <summary>XSetWindowAttributes of Xlib.h.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct SetWindowAttributes
        {
            public nuint BackgroundPixmap, BackgroundPixel, BorderPixmap, BorderPixel;
            public int BitGravity, WinGravity, BackingStore;
            public nuint BackingPlanes, BackingPixel;
            public int SaveUnder;
            public nint EventMask, DoNotPropagateMask;
            public int OverrideRedirect;
            public nuint Colormap, Cursor;
        }

        /// <summary>XClientMessageEvent, as long as a whole XEvent.</summary>
        [StructLayout(LayoutKind.Sequential, Size = 192)]
        private struct ClientMessage
        {
            public int Type;
            public nuint Serial;
            public int SendEvent;
            public IntPtr Display;
            public nuint Window, MessageType;
            public int Format;
            public nint Data0, Data1, Data2, Data3, Data4;
        }

        private const string Lib = "libX11.so.6";
        [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] private static partial IntPtr XOpenDisplay(string name);
        [LibraryImport(Lib)] private static partial int XCloseDisplay(IntPtr display);
        [LibraryImport(Lib)] private static partial int XSync(IntPtr display, int discard);
        [LibraryImport(Lib)] private static partial int XFlush(IntPtr display);
        [LibraryImport(Lib)] private static partial int XFree(IntPtr data);
        [LibraryImport(Lib)] private static partial nuint XDefaultRootWindow(IntPtr display);
        [LibraryImport(Lib)] private static partial int XRaiseWindow(IntPtr display, nuint window);
        [LibraryImport(Lib)] private static partial int XMapWindow(IntPtr display, nuint window);
        [LibraryImport(Lib)] private static partial int XDestroyWindow(IntPtr display, nuint window);
        [LibraryImport(Lib)] private static partial int XNextEvent(IntPtr display, IntPtr e);
        [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] private static partial int XStoreName(IntPtr display, nuint window, string name);
        [LibraryImport(Lib, StringMarshalling = StringMarshalling.Utf8)] private static partial nuint XInternAtom(IntPtr display, string name, int onlyIfExists);
        [LibraryImport(Lib)] private static partial nuint XCreateSimpleWindow(IntPtr display, nuint parent, int x, int y, uint width, uint height, uint border, nuint borderColor, nuint background);
        [LibraryImport(Lib)] private static partial int XChangeWindowAttributes(IntPtr display, nuint window, nuint mask, ref SetWindowAttributes attributes);
        [LibraryImport(Lib)] private static partial int XChangeProperty(IntPtr display, nuint window, nuint property, nuint type, int format, int mode, [In] nuint[] data, int count);
        [LibraryImport(Lib)] private static partial int XGetWindowProperty(IntPtr display, nuint window, nuint property, nint offset, nint length, int delete, nuint type, out nuint realType, out int format, out nuint count, out nuint left, out IntPtr data);
        [LibraryImport(Lib)] private static partial int XQueryPointer(IntPtr display, nuint window, out nuint root, out nuint child, out int rootX, out int rootY, out int x, out int y, out uint mask);
        [LibraryImport(Lib)] private static partial int XSendEvent(IntPtr display, nuint window, int propagate, nint mask, ref ClientMessage e);
        [LibraryImport("libXext.so.6")] private static partial void XShapeCombineRectangles(IntPtr display, nuint window, int kind, int x, int y, ref ShapeRectangle rectangles, int count, int op, int ordering);
        [LibraryImport("libXfixes.so.3")] private static partial void XFixesSelectSelectionInput(IntPtr display, nuint window, nuint selection, nuint mask);
    }
}
