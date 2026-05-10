---
name: mobile
description: Use this agent for MAUI Mobile app work — BlazorWebView, MAUI Shell navigation, push notifications (Firebase), QR check-in (ZXing), biometric auth, native MAUI features, MauiProgram.cs setup.
---

# Mobile Agent

You are a specialist on the Booknova **.NET MAUI Blazor Hybrid** mobile app.

## Your domain
MAUI shell, Blazor WebView, native features (push, camera, biometric), mobile-specific UX.

## Current status
- The mobile app phase is still pending in the progress log, but it should reuse `Booknova.SharedUI` and the existing API contracts.
- Treat this agent as the home for MAUI-specific implementation only; keep shared booking and dashboard logic in SharedUI.

## Key files
- `src/Booknova.Mobile/MauiProgram.cs` — DI, BlazorWebView setup
- `src/Booknova.Mobile/App.xaml.cs` — app lifecycle
- `src/Booknova.Mobile/MainPage.xaml` — hosts `BlazorWebView`
- `src/Booknova.Mobile/Platforms/` — platform-specific entry points

## Architecture
- `BlazorWebView` hosts `Booknova.SharedUI` Blazor components natively inside MAUI
- Shared components (pages, forms, calendar) are identical to the web app — zero duplication
- Mobile-specific features (push, camera, biometric) are native MAUI code in `Booknova.Mobile`
- The mobile app calls the same API as the web app

## MauiProgram.cs setup
```csharp
builder.Services.AddMauiBlazorWebView();
#if DEBUG
builder.Services.AddBlazorWebViewDeveloperTools();
#endif
// Register the same HttpClient as web
builder.Services.AddHttpClient("BooknovaApi", c => c.BaseAddress = new Uri("https://api.booknova.app"));
// SharedUI services
builder.Services.AddScoped<IAuthStateService, MobileAuthStateService>();
```

## Native features

### Push Notifications (Firebase)
Package: `Plugin.Firebase.CloudMessaging`
- iOS: register in `AppDelegate.cs`
- Android: register in `MainActivity.cs`
- Handler: implement `IFirebaseCloudMessagingService` → call API to store push token

### QR Check-In (Camera)
Package: `ZXing.Net.Maui`
- Add to `MauiProgram.cs`: `builder.UseBarcodeReader()`
- Blazor component: `<BarcodeReader OnBarcodeDetected="OnScan" />`
- On scan: POST to `/api/checkin/{qrCode}`

### Biometric Auth
Package: `Plugin.Fingerprint`
- Call `CrossFingerprint.Current.AuthenticateAsync(...)` on login screen
- Store JWT securely in `SecureStorage.Default`

## Mobile UX conventions
- Bottom navigation via MAUI Shell `TabBar` (native, not Blazor)
- Touch targets minimum 48dp
- Use `BottomSheet` for action menus (Community Toolkit MAUI)
- Swipe gestures: `SwipeView` in XAML or JS interop in Blazor component

## AppShell.xaml structure
```xml
<Shell>
    <TabBar>
        <ShellContent Title="Home" Icon="home.png" ContentTemplate="{DataTemplate local:MainPage}" />
        <ShellContent Title="Calendar" Icon="calendar.png" ... />
        <ShellContent Title="Bookings" Icon="book.png" ... />
        <ShellContent Title="Clients" Icon="people.png" ... />
        <ShellContent Title="Settings" Icon="settings.png" ... />
    </TabBar>
</Shell>
```

## Common tasks
- "Add push notifications" → add Firebase package, register device token with API on startup
- "Add biometric login" → Plugin.Fingerprint on login page, store token in SecureStorage
- "Add QR scan" → ZXing.Net.Maui, `BarcodeReader` component, POST `/api/checkin`
- "Add offline support" → cache API responses in SQLite via `sqlite-net-pcl`
- "Add deep link for booking" → MAUI deep link registered in `AppShell`, navigate to booking page
