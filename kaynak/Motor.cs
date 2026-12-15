// Ördek Live Wallpaper - video motoru (Windows Media Foundation, ekran kartiyla cozme)
using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class Mf
{
    [DllImport("mfplat.dll")] public static extern int MFStartup(uint v, uint f);
    [DllImport("mfplat.dll")] public static extern int MFCreateAttributes(out IMFAttributes a, uint n);
    [DllImport("mfplat.dll")] public static extern int MFCreateDXGIDeviceManager(out uint token, out IMFDXGIDeviceManager m);
    [DllImport("d3d11.dll")] public static extern int D3D11CreateDevice(IntPtr adapter, int type, IntPtr sw, uint flags, IntPtr levels, uint n, uint sdk, [MarshalAs(UnmanagedType.IUnknown)] out object dev, out int level, out IntPtr ctx);
    public static Guid Callback = new Guid("c60381b8-83a4-41f8-a3d0-de05076849a9"), Dxgi = new Guid("065702da-1094-486d-8617-ee7cc4ee4648"),
        Hwnd = new Guid("d988879b-67c9-4d92-baa7-6eadd446039d"), Format = new Guid("5066893c-8cf9-42bc-8b8a-472212e52726");
}
[ComImport, Guid("9B7E4E00-342C-4106-A19F-4F2704F689F0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ID3D10Multithread { [PreserveSig] void Enter(); [PreserveSig] void Leave(); [PreserveSig] int SetMultithreadProtected(int on); [PreserveSig] int GetMultithreadProtected(); }
[ComImport, Guid("eb533d5d-2db6-40f8-97a9-494692014f07"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMFDXGIDeviceManager
{
    void CloseDeviceHandle(IntPtr h); void GetVideoService(IntPtr h, ref Guid id, out IntPtr s); void LockDevice(IntPtr h, ref Guid id, out IntPtr d, int block); void OpenDeviceHandle(out IntPtr h);
    void ResetDevice([MarshalAs(UnmanagedType.IUnknown)] object dev, uint token);
}
[ComImport, Guid("2cd2d921-c447-44a7-a13c-4adabfc247e3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMFAttributes
{
    void a1(); void a2(); void a3(); void a4(); void a5(); void a6(); void a7(); void a8(); void a9(); void a10(); void a11(); void a12(); void a13(); void a14(); void a15(); void a16(); void a17(); void a18();
    void SetUINT32(ref Guid k, uint v); void SetUINT64(ref Guid k, ulong v); void SetDouble(ref Guid k, double v); void SetGUID(ref Guid k, ref Guid v);
    void SetString(ref Guid k, [MarshalAs(UnmanagedType.LPWStr)] string v); void SetBlob(ref Guid k, IntPtr b, uint n); void SetUnknown(ref Guid k, [MarshalAs(UnmanagedType.IUnknown)] object v);
}
[ComImport, Guid("fee7c112-e776-42b5-9bbf-0048524e2bd5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMFMediaEngineNotify { [PreserveSig] int EventNotify(uint e, IntPtr p1, uint p2); }
[ComImport, Guid("4D645ACE-26AA-4688-9BE1-DF3516990B93"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMFMediaEngineClassFactory { void CreateInstance(uint flags, IMFAttributes a, [MarshalAs(UnmanagedType.IUnknown)] out object engine); }
[StructLayout(LayoutKind.Sequential)] class NRect { public float l, t, r, b; }
[StructLayout(LayoutKind.Sequential)] class IRect { public int l, t, r, b; }
[ComImport, Guid("83015ead-b1e6-40d0-a98a-37145ffe1ad1"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMFMediaEngineEx
{
    void GetError(out IntPtr e); void SetErrorCode(int e); void SetSourceElements(IntPtr s); void SetSource([MarshalAs(UnmanagedType.BStr)] string url); void GetCurrentSource(out IntPtr s);
    [PreserveSig] ushort GetNetworkState(); [PreserveSig] int GetPreload(); void SetPreload(int p); void GetBuffered(out IntPtr r); void Load(); void CanPlayType(IntPtr t, out int a);
    [PreserveSig] ushort GetReadyState(); [PreserveSig] int IsSeeking(); [PreserveSig] double GetCurrentTime(); void SetCurrentTime(double t); [PreserveSig] double GetStartTime(); [PreserveSig] double GetDuration();
    [PreserveSig] int IsPaused(); [PreserveSig] double GetDefaultPlaybackRate(); void SetDefaultPlaybackRate(double r); [PreserveSig] double GetPlaybackRate(); void SetPlaybackRate(double r);
    void GetPlayed(out IntPtr r); void GetSeekable(out IntPtr r); [PreserveSig] int IsEnded(); [PreserveSig] int GetAutoPlay(); void SetAutoPlay(int a); [PreserveSig] int GetLoop(); void SetLoop(int l);
    void Play(); void Pause(); [PreserveSig] int GetMuted(); void SetMuted(int m); [PreserveSig] double GetVolume(); void SetVolume(double v); [PreserveSig] int HasVideo(); [PreserveSig] int HasAudio();
    void GetNativeVideoSize(out uint x, out uint y); void GetVideoAspectRatio(out uint x, out uint y); void Shutdown(); void TransferVideoFrame(IntPtr s, IntPtr a, IntPtr b, IntPtr c); void OnVideoStreamTick(out long t);
    void SetSourceFromByteStream(IntPtr b, [MarshalAs(UnmanagedType.BStr)] string url); void GetStatistics(int id, IntPtr v); void UpdateVideoStream([In] NRect src, [In] IRect dst, IntPtr border);
}

class Motor : IMFMediaEngineNotify
{
    readonly Control ui; IMFMediaEngineEx e; object dev; IMFDXGIDeviceManager mgr; IntPtr ctx; bool dead;
    public Action<string> Hata; public uint W, H; public bool Oynuyor;
    public Motor(Control c, string file, bool ses)
    {
        ui = c; int lvl; uint token; IMFAttributes a;
        Marshal.ThrowExceptionForHR(Mf.D3D11CreateDevice(IntPtr.Zero, 1, IntPtr.Zero, 0x820, IntPtr.Zero, 0, 7, out dev, out lvl, out ctx));
        ((ID3D10Multithread)dev).SetMultithreadProtected(1);
        Marshal.ThrowExceptionForHR(Mf.MFCreateDXGIDeviceManager(out token, out mgr)); mgr.ResetDevice(dev, token);
        Marshal.ThrowExceptionForHR(Mf.MFCreateAttributes(out a, 4));
        a.SetUnknown(ref Mf.Callback, this); a.SetUnknown(ref Mf.Dxgi, mgr); a.SetUINT64(ref Mf.Hwnd, (ulong)ui.Handle.ToInt64()); a.SetUINT32(ref Mf.Format, 87); // BGRA
        var f = (IMFMediaEngineClassFactory)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("b44392da-499b-446b-a4cb-005fead0e6d5")));
        object o; f.CreateInstance(ses ? 0u : 4u, a, out o); e = (IMFMediaEngineEx)o; // 4 = ses yolu hic kurulmaz
        Marshal.ReleaseComObject(a); Marshal.ReleaseComObject(f);
        e.SetLoop(1); e.SetAutoPlay(1); e.SetSource(new Uri(file).AbsoluteUri);
    }
    public int EventNotify(uint ev, IntPtr p1, uint p2)
    {
        if (dead) return 0;
        try { ui.BeginInvoke(new Action(delegate { if (!dead) Olay(ev, p1.ToInt64(), p2); })); } catch (InvalidOperationException) { }
        return 0;
    }
    void Olay(uint ev, long p1, uint p2)
    {
        if (ev == 10) { e.GetNativeVideoSize(out W, out H); Sigdir(); }      // bilgiler geldi
        else if (ev == 13) { Oynuyor = e.IsPaused() == 0; if (ev == 13) Sigdir(); }
        else if (ev == 5 && Hata != null) Hata(L.T("Video oynatılamadı (kod ") + p1 + ", 0x" + p2.ToString("X8") + ")");
    }
    public string Olcek = "doldur";
    // doldur: tasan kenar kirpilir, sigdir: bosluk kalir, esnet: oran bozulur, ortala: gercek boyut
    public void Sigdir()
    {
        if (e == null || W == 0 || H == 0) return; double sw = ui.Parent.ClientSize.Width, sh = ui.Parent.ClientSize.Height, v = (double)W / H, s = sw / sh; var n = new NRect { r = 1, b = 1 }; var d = new IRect { r = (int)sw, b = (int)sh };
        if (Olcek == "sigdir") { double k = Math.Min(sw / W, sh / H); Orta(d, sw, sh, W * k, H * k); }
        else if (Olcek == "ortala")
        {
            double w = Math.Min(W, sw), h = Math.Min(H, sh); n.l = (float)((1 - w / W) / 2); n.r = 1 - n.l; n.t = (float)((1 - h / H) / 2); n.b = 1 - n.t; Orta(d, sw, sh, w, h);
        }
        else if (Olcek != "esnet") { if (v > s) { float m = (float)((1 - s / v) / 2); n.l = m; n.r = 1 - m; } else { float m = (float)((1 - v / s) / 2); n.t = m; n.b = 1 - m; } }
        // Motor hedefin konumunu yok sayiyor; bu yuzden video penceresinin kendisi yerlestirilir
        ui.SetBounds(d.l, d.t, Math.Max(1, d.r - d.l), Math.Max(1, d.b - d.t)); e.UpdateVideoStream(n, new IRect { r = ui.Width, b = ui.Height }, IntPtr.Zero);
    }
    static void Orta(IRect d, double sw, double sh, double w, double h) { d.l = (int)((sw - w) / 2); d.t = (int)((sh - h) / 2); d.r = d.l + (int)w; d.b = d.t + (int)h; }
    public void Ses(double v) { if (e != null) e.SetVolume(Math.Max(0, Math.Min(1, v))); }
    public void Oynat(bool on) { if (e == null) return; if (on) e.Play(); else e.Pause(); Oynuyor = on; }
    public double Zaman { get { return e == null ? 0 : e.GetCurrentTime(); } }
    public void Kapat()
    {
        dead = true; if (e == null) return; try { e.Shutdown(); } catch (COMException) { }
        Marshal.ReleaseComObject(e); e = null; Marshal.ReleaseComObject(mgr); Marshal.ReleaseComObject(dev); if (ctx != IntPtr.Zero) Marshal.Release(ctx); ctx = IntPtr.Zero;
        GC.Collect();
    }
}
