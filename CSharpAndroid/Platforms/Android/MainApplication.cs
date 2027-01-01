using Android.App;
using Android.Runtime;

namespace CSharpAndroid;

[Application]
public class MainApplication : Application
{
    public MainApplication(IntPtr handle, JniHandleOwnership ownership) : base(handle, ownership) { }
}