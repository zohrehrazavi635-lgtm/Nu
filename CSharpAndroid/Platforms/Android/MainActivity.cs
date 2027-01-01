using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Widget;
using Android.Graphics.Color;

namespace CSharpAndroid;

[Activity(Theme = "@android:style/Theme.Material.Light.NoActionBar", MainLauncher = true,
    Exported = true,
    ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation |
    ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize |
    ConfigChanges.Density)]
public class MainActivity : Activity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        var layout = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        layout.SetPadding(40, 80, 40, 40);
        layout.SetBackgroundColor(Color.Rgb(16, 19, 26));

        var title = new TextView(this)
        {
            Text = "CSharp Runtime",
            TextSize = 28,
            Typeface = Android.Graphics.Typeface.DefaultBold
        };
        title.SetTextColor(Color.White);

        var status = new TextView(this)
        {
            Text = "NATIVE ANDROID TEST",
            TextSize = 18
        };
        status.SetTextColor(Color.Rgb(85, 214, 165));

        var details = new TextView(this)
        {
            Text = "If this screen stays open, Android can launch the APK. MAUI startup is the next component to test.",
            TextSize = 16
        };
        details.SetTextColor(Color.White);

        layout.AddView(title);
        layout.AddView(status);
        layout.AddView(details);
        SetContentView(layout);
    }
}