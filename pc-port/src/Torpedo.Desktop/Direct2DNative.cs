using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Torpedo.Desktop;

internal static unsafe class Direct2DNative
{
    public const int D2DERR_RECREATE_TARGET = unchecked((int)0x8899000C);
    public const int D2D1_BITMAP_INTERPOLATION_MODE_NEAREST_NEIGHBOR = 0;
    public const int D2D1_ANTIALIAS_MODE_ALIASED = 1;
    public const int D2D1_TEXT_ANTIALIAS_MODE_CLEARTYPE = 1;

    private static readonly Guid IID_ID2D1Factory = new("06152247-6f50-465a-9245-118bfd3b6007");
    private static readonly Guid IID_IDWriteFactory = new("b859ee5a-d838-4b5b-a2e8-1adc7d93db48");

    [DllImport("d2d1.dll")]
    private static extern int D2D1CreateFactory(int factoryType, ref Guid riid, IntPtr pFactoryOptions, out IntPtr ppIFactory);

    [DllImport("dwrite.dll")]
    private static extern int DWriteCreateFactory(int factoryType, ref Guid iid, out IntPtr factory);

    [StructLayout(LayoutKind.Sequential)]
    public struct D2D1_SIZE_U(uint width, uint height)
    {
        public uint Width = width;
        public uint Height = height;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct D2D1_POINT_2F(float x, float y)
    {
        public float X = x;
        public float Y = y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct D2D1_RECT_F(float left, float top, float right, float bottom)
    {
        public float Left = left;
        public float Top = top;
        public float Right = right;
        public float Bottom = bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct D2D1_ELLIPSE(float x, float y, float rx, float ry)
    {
        public float X = x;
        public float Y = y;
        public float RadiusX = rx;
        public float RadiusY = ry;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct D2D1_COLOR_F(float r, float g, float b, float a)
    {
        public float R = r;
        public float G = g;
        public float B = b;
        public float A = a;

        public static D2D1_COLOR_F FromColor(Color c) => new(c.R / 255f, c.G / 255f, c.B / 255f, c.A / 255f);
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct D2D1_MATRIX_3X2_F
    {
        public float M11, M12, M21, M22, M31, M32;
        public static D2D1_MATRIX_3X2_F Identity => new() { M11 = 1, M22 = 1 };
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct D2D1_PIXEL_FORMAT
    {
        public int Format; // DXGI_FORMAT_B8G8R8A8_UNORM = 87
        public int AlphaMode; // D2D1_ALPHA_MODE_PREMULTIPLIED = 1
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct D2D1_RENDER_TARGET_PROPERTIES
    {
        public int Type;
        public D2D1_PIXEL_FORMAT PixelFormat;
        public float DpiX;
        public float DpiY;
        public int Usage;
        public int MinLevel;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct D2D1_HWND_RENDER_TARGET_PROPERTIES
    {
        public IntPtr Hwnd;
        public D2D1_SIZE_U PixelSize;
        public int PresentOptions;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct D2D1_BITMAP_PROPERTIES
    {
        public D2D1_PIXEL_FORMAT PixelFormat;
        public float DpiX;
        public float DpiY;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct D2D1_STROKE_STYLE_PROPERTIES
    {
        public int StartCap;
        public int EndCap;
        public int DashCap;
        public int LineJoin;
        public float MiterLimit;
        public int DashStyle;
        public float DashOffset;
    }

    private static IntPtr VTableSlot(IntPtr comPtr, int index) => (*(IntPtr**)comPtr)[index];

    public static void Release(ref IntPtr comPtr)
    {
        if (comPtr == IntPtr.Zero) return;
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, uint>)VTableSlot(comPtr, 2);
        fn(comPtr);
        comPtr = IntPtr.Zero;
    }

    public static IntPtr CreateD2DFactory()
    {
        var iid = IID_ID2D1Factory;
        int hr = D2D1CreateFactory(0 /* SINGLE_THREADED */, ref iid, IntPtr.Zero, out var factory);
        if (hr < 0) Marshal.ThrowExceptionForHR(hr);
        return factory;
    }

    public static IntPtr CreateDWriteFactory()
    {
        var iid = IID_IDWriteFactory;
        int hr = DWriteCreateFactory(0 /* SHARED */, ref iid, out var factory);
        if (hr < 0) Marshal.ThrowExceptionForHR(hr);
        return factory;
    }

    public static IntPtr CreateHwndRenderTarget(IntPtr d2dFactory, IntPtr hwnd, uint width, uint height, bool vsync = false)
    {
        var rtProps = new D2D1_RENDER_TARGET_PROPERTIES
        {
            Type = 0, // DEFAULT (hardware with WARP fallback)
            PixelFormat = new D2D1_PIXEL_FORMAT { Format = 87, AlphaMode = 1 },
            DpiX = 96f,
            DpiY = 96f,
        };
        var hwndProps = new D2D1_HWND_RENDER_TARGET_PROPERTIES
        {
            Hwnd = hwnd,
            PixelSize = new D2D1_SIZE_U(Math.Max(1u, width), Math.Max(1u, height)),
            PresentOptions = vsync ? 0 : 2, // D2D1_PRESENT_OPTIONS_NONE = 0, IMMEDIATELY = 2
        };
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, D2D1_RENDER_TARGET_PROPERTIES*, D2D1_HWND_RENDER_TARGET_PROPERTIES*, out IntPtr, int>)VTableSlot(d2dFactory, 14);
        int hr = fn(d2dFactory, &rtProps, &hwndProps, out var rt);
        if (hr < 0) Marshal.ThrowExceptionForHR(hr);
        return rt;
    }

    public static IntPtr CreateStrokeStyle(IntPtr d2dFactory, int dashStyle)
    {
        var props = new D2D1_STROKE_STYLE_PROPERTIES
        {
            StartCap = 0, EndCap = 0, DashCap = 1, LineJoin = 0, MiterLimit = 10f,
            DashStyle = dashStyle == 2 ? 5 : dashStyle, DashOffset = 0f,
        };
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, D2D1_STROKE_STYLE_PROPERTIES*, float*, uint, out IntPtr, int>)VTableSlot(d2dFactory, 11);
        int hr;
        IntPtr style;
        if (dashStyle == 2)
        {
            float* dashes = stackalloc float[2] { 1f, 2f };
            hr = fn(d2dFactory, &props, dashes, 2, out style);
        }
        else
        {
            hr = fn(d2dFactory, &props, null, 0, out style);
        }
        if (hr < 0) Marshal.ThrowExceptionForHR(hr);
        return style;
    }

    public static IntPtr CreateTextFormat(IntPtr dwriteFactory, string fontFamily, float fontSize, int weight = 400)
    {
        fixed (char* familyPtr = fontFamily)
        fixed (char* localePtr = "zh-CN")
        {
            var fn = (delegate* unmanaged[Stdcall]<IntPtr, char*, IntPtr, int, int, int, float, char*, out IntPtr, int>)VTableSlot(dwriteFactory, 15);
            int hr = fn(dwriteFactory, familyPtr, IntPtr.Zero, weight, 0, 5, fontSize, localePtr, out var format);
            if (hr < 0) Marshal.ThrowExceptionForHR(hr);
            return format;
        }
    }

    public static void SetTextAlignment(IntPtr textFormat, int alignment)
    {
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, int, int>)VTableSlot(textFormat, 3);
        fn(textFormat, alignment);
    }

    public static void SetParagraphAlignment(IntPtr textFormat, int alignment)
    {
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, int, int>)VTableSlot(textFormat, 4);
        fn(textFormat, alignment);
    }

    public static void SetWordWrapping(IntPtr textFormat, int wrapping)
    {
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, int, int>)VTableSlot(textFormat, 5);
        fn(textFormat, wrapping);
    }

    public static IntPtr CreateSolidColorBrush(IntPtr rt, Color color)
    {
        var c = D2D1_COLOR_F.FromColor(color);
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, D2D1_COLOR_F*, IntPtr, out IntPtr, int>)VTableSlot(rt, 8);
        int hr = fn(rt, &c, IntPtr.Zero, out var brush);
        if (hr < 0) Marshal.ThrowExceptionForHR(hr);
        return brush;
    }

    public static void SetBrushColor(IntPtr brush, Color color)
    {
        var c = D2D1_COLOR_F.FromColor(color);
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, D2D1_COLOR_F*, void>)VTableSlot(brush, 8);
        fn(brush, &c);
    }

    public static IntPtr CreateBitmapFromPixels(IntPtr rt, int width, int height, int[] pixels)
    {
        var size = new D2D1_SIZE_U((uint)width, (uint)height);
        var props = new D2D1_BITMAP_PROPERTIES
        {
            PixelFormat = new D2D1_PIXEL_FORMAT { Format = 87, AlphaMode = 1 },
            DpiX = 96f,
            DpiY = 96f,
        };
        fixed (int* ptr = pixels)
        {
            var fn = (delegate* unmanaged[Stdcall]<IntPtr, D2D1_SIZE_U, IntPtr, uint, D2D1_BITMAP_PROPERTIES*, out IntPtr, int>)VTableSlot(rt, 4);
            int hr = fn(rt, size, (IntPtr)ptr, (uint)(width * 4), &props, out var bitmap);
            if (hr < 0) Marshal.ThrowExceptionForHR(hr);
            return bitmap;
        }
    }

    public static IntPtr CreateBitmapFromGdi(IntPtr rt, Bitmap source)
    {
        var rect = new Rectangle(0, 0, source.Width, source.Height);
        var data = source.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        try
        {
            var size = new D2D1_SIZE_U((uint)source.Width, (uint)source.Height);
            var props = new D2D1_BITMAP_PROPERTIES
            {
                PixelFormat = new D2D1_PIXEL_FORMAT { Format = 87, AlphaMode = 1 },
                DpiX = 96f,
                DpiY = 96f,
            };
            var fn = (delegate* unmanaged[Stdcall]<IntPtr, D2D1_SIZE_U, IntPtr, uint, D2D1_BITMAP_PROPERTIES*, out IntPtr, int>)VTableSlot(rt, 4);
            int hr = fn(rt, size, data.Scan0, (uint)data.Stride, &props, out var bitmap);
            if (hr < 0) Marshal.ThrowExceptionForHR(hr);
            return bitmap;
        }
        finally
        {
            source.UnlockBits(data);
        }
    }

    public static void Resize(IntPtr rt, uint width, uint height)
    {
        var size = new D2D1_SIZE_U(Math.Max(1u, width), Math.Max(1u, height));
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, D2D1_SIZE_U*, int>)VTableSlot(rt, 58);
        fn(rt, &size);
    }

    public static void SetAntialiasMode(IntPtr rt, int mode)
    {
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, int, void>)VTableSlot(rt, 32);
        fn(rt, mode);
    }

    public static void BeginDraw(IntPtr rt)
    {
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, void>)VTableSlot(rt, 48);
        fn(rt);
    }

    public static int EndDraw(IntPtr rt)
    {
        ulong t1, t2;
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, ulong*, ulong*, int>)VTableSlot(rt, 49);
        return fn(rt, &t1, &t2);
    }

    public static void Clear(IntPtr rt, Color color)
    {
        var c = D2D1_COLOR_F.FromColor(color);
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, D2D1_COLOR_F*, void>)VTableSlot(rt, 47);
        fn(rt, &c);
    }

    public static void PushAxisAlignedClip(IntPtr rt, D2D1_RECT_F rect)
    {
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, D2D1_RECT_F*, int, void>)VTableSlot(rt, 45);
        fn(rt, &rect, D2D1_ANTIALIAS_MODE_ALIASED);
    }

    public static void PopAxisAlignedClip(IntPtr rt)
    {
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, void>)VTableSlot(rt, 46);
        fn(rt);
    }

    public static void DrawBitmap(IntPtr rt, IntPtr bitmap, D2D1_RECT_F dest, D2D1_RECT_F? src = null, float opacity = 1f)
    {
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, IntPtr, D2D1_RECT_F*, float, int, D2D1_RECT_F*, void>)VTableSlot(rt, 26);
        if (src is D2D1_RECT_F s)
            fn(rt, bitmap, &dest, opacity, D2D1_BITMAP_INTERPOLATION_MODE_NEAREST_NEIGHBOR, &s);
        else
            fn(rt, bitmap, &dest, opacity, D2D1_BITMAP_INTERPOLATION_MODE_NEAREST_NEIGHBOR, null);
    }

    public static void DrawLine(IntPtr rt, float x1, float y1, float x2, float y2, IntPtr brush, float strokeWidth, IntPtr strokeStyle = default)
    {
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, D2D1_POINT_2F, D2D1_POINT_2F, IntPtr, float, IntPtr, void>)VTableSlot(rt, 15);
        fn(rt, new D2D1_POINT_2F(x1, y1), new D2D1_POINT_2F(x2, y2), brush, strokeWidth, strokeStyle);
    }

    public static void DrawRectangle(IntPtr rt, D2D1_RECT_F rect, IntPtr brush, float strokeWidth, IntPtr strokeStyle = default)
    {
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, D2D1_RECT_F*, IntPtr, float, IntPtr, void>)VTableSlot(rt, 16);
        fn(rt, &rect, brush, strokeWidth, strokeStyle);
    }

    public static void FillRectangle(IntPtr rt, D2D1_RECT_F rect, IntPtr brush)
    {
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, D2D1_RECT_F*, IntPtr, void>)VTableSlot(rt, 17);
        fn(rt, &rect, brush);
    }

    public static void DrawEllipse(IntPtr rt, float cx, float cy, float rx, float ry, IntPtr brush, float strokeWidth, IntPtr strokeStyle = default)
    {
        var e = new D2D1_ELLIPSE(cx, cy, rx, ry);
        var fn = (delegate* unmanaged[Stdcall]<IntPtr, D2D1_ELLIPSE*, IntPtr, float, IntPtr, void>)VTableSlot(rt, 20);
        fn(rt, &e, brush, strokeWidth, strokeStyle);
    }

    public static void DrawText(IntPtr rt, string text, IntPtr textFormat, D2D1_RECT_F layoutRect, IntPtr brush, int options = 0)
    {
        fixed (char* ptr = text)
        {
            var fn = (delegate* unmanaged[Stdcall]<IntPtr, char*, uint, IntPtr, D2D1_RECT_F*, IntPtr, int, int, void>)VTableSlot(rt, 27);
            fn(rt, ptr, (uint)text.Length, textFormat, &layoutRect, brush, options, 0 /* NATURAL */);
        }
    }
}
