using Android.Runtime;
using AndroidX.Activity.Result;
using Maui.Health.Platforms.Android.Extensions;

namespace Maui.Health.Platforms.Android.Callbacks;

internal sealed class AndroidActivityResultCallback<TResult> : ResultOnlyCallbackBase<TResult>, IActivityResultCallback
    where TResult : class, IJavaObject
{
    public AndroidActivityResultCallback(CancellationToken cancellationToken) : base(cancellationToken)
    { }

    public void OnActivityResult(Java.Lang.Object? result)
    {
        // Java calls this, so an exception escaping it is unhandled and ends the app; the awaiting caller gets it instead.
        try
        {
            // Not a cast: the Health Connect app (Android 13 and older) answers a cancelled or refused request with
            // kotlin.collections.EmptySet, which has no managed binding, so `(ISet)result` throws InvalidCastException.
            ReportSuccess(result.AsJavaInterface<TResult>());
        }
        catch (Exception exception)
        {
            ReportFailure(exception);
        }
    }
}
