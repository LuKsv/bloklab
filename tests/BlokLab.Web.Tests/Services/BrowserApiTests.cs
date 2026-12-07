using BlokLab.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace BlokLab.Web.Tests.Services;

public sealed class BrowserApiTests : BunitContext
{
    private const string ModulePath = "./js/interop.js";

    [Fact]
    public async Task BrowserOperations_LoadModuleLazilyAndUseItsExports()
    {
        var Module = JSInterop.SetupModule(ModulePath);
        Module.Setup<ElementSize>("getElementSize", _ => true).SetResult(new(640, 480));
        Module.SetupVoid("capturePointer", _ => true).SetVoidResult();
        Module.SetupVoid("releasePointer", _ => true).SetVoidResult();
        Module.SetupVoid("copyText", _ => true).SetVoidResult();
        Module.Setup<string>("readText", _ => true).SetResult("BlokScript");
        Module.SetupVoid("downloadText", _ => true).SetVoidResult();
        Module.SetupVoid("downloadBytes", _ => true).SetVoidResult();
        Module.Setup<string?>("getStorageItem", _ => true).SetResult("saved");
        Module.SetupVoid("setStorageItem", _ => true).SetVoidResult();
        Module.SetupVoid("removeStorageItem", _ => true).SetVoidResult();
        BrowserApi Browser = new(JSInterop.JSRuntime);

        Assert.Empty(JSInterop.Invocations);
        Assert.Equal(new ElementSize(640, 480), await Browser.GetElementSizeAsync(default));
        await Browser.CapturePointerAsync(default, 17);
        await Browser.ReleasePointerAsync(default, 17);
        Assert.True(await Browser.CopyTextAsync("test"));
        Assert.Equal("BlokScript", await Browser.ReadTextAsync());
        await Browser.DownloadTextAsync("test.txt", "tekst");
        byte[] Bytes = [0, 1, 255];
        await Browser.DownloadBytesAsync("test.bin", Bytes);
        Assert.Equal("saved", await Browser.GetStorageItemAsync("key"));
        await Browser.SetStorageItemAsync("key", "value");
        await Browser.RemoveStorageItemAsync("key");

        Assert.Equal(1, JSInterop.Invocations.Count(invocation => invocation.Identifier == "import"));
        Assert.Equal(Bytes, Module.VerifyInvoke("downloadBytes").Arguments[1]);
        Assert.Equal(["key", "value"], Module.VerifyInvoke("setStorageItem").Arguments);
        await Browser.DisposeAsync();
    }

    [Fact]
    public async Task CopyTextAsync_WhenClipboardThrows_ReturnsFalse()
    {
        var Module = JSInterop.SetupModule(ModulePath);
        Module.SetupVoid("copyText", _ => true).SetException(new JSException("NotAllowedError"));
        BrowserApi Browser = new(JSInterop.JSRuntime);

        Assert.False(await Browser.CopyTextAsync("tekst"));
    }

    [Fact]
    public async Task ReadTextAsync_WhenClipboardThrows_ReturnsNull()
    {
        var Module = JSInterop.SetupModule(ModulePath);
        Module.Setup<string>("readText", _ => true).SetException(new JSException("NotAllowedError"));
        BrowserApi Browser = new(JSInterop.JSRuntime);

        Assert.Null(await Browser.ReadTextAsync());
    }
}
