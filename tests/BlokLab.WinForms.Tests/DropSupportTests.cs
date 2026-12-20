namespace BlokLab.WinForms.Tests;

/// <summary>Drops are accepted only on an STA thread, where OLE can register them without hanging (NAP-069).</summary>
public sealed class DropSupportTests
{
    [Fact]
    public void OnlyAnStaThread_AcceptsDrops()
    {
        bool sta = false;
        bool mta = true;
        var staThread = new Thread(() => sta = DropSupport.Available);
        staThread.SetApartmentState(ApartmentState.STA);
        var mtaThread = new Thread(() => mta = DropSupport.Available);
        mtaThread.SetApartmentState(ApartmentState.MTA);

        staThread.Start();
        mtaThread.Start();
        staThread.Join();
        mtaThread.Join();

        Assert.True(sta);
        Assert.False(mta);
    }

    [Fact]
    public void OnAnMtaThread_TheMainWindow_GetsItsHandle_WithoutDrops()
    {
        bool allow = true;
        var thread = new Thread(() =>
        {
            using var form = new MainForm(() => false);
            _ = form.Handle;
            _ = form.Canvas.Handle;
            allow = form.AllowDrop || form.Canvas.AllowDrop;
        });
        thread.SetApartmentState(ApartmentState.MTA);
        thread.Start();

        Assert.True(thread.Join(TimeSpan.FromSeconds(20)), "The main window did not get its handle within 20 s on an MTA thread.");
        Assert.False(allow);
    }
}
