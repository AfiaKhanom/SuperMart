using System;
using System.Threading;

namespace Kivvi.Plugin.Misc.ImageOptimizer.Services;

/// <summary>
/// Switches <see cref="OverridenPictureService"/>'s upload conversion off for the current async flow.
///
/// Needed because the bulk converter and the restore action both call IPictureService.UpdatePictureAsync,
/// and with ConvertOnUpload switched on the override would act on those calls too. For restore that is
/// not a nuisance but a correctness bug: putting a PNG back would immediately re-encode it to WebP and
/// the restore would silently do nothing.
///
/// AsyncLocal rather than a field, so the flag follows one request's async flow and cannot leak into a
/// concurrent upload on another thread.
/// </summary>
public static class PictureConversionSuppression
{
    private static readonly AsyncLocal<bool> _suppressed = new();

    public static bool IsSuppressed => _suppressed.Value;

    public static IDisposable Begin()
    {
        return new Scope();
    }

    private sealed class Scope : IDisposable
    {
        private readonly bool _previous;

        public Scope()
        {
            _previous = _suppressed.Value;
            _suppressed.Value = true;
        }

        public void Dispose()
        {
            _suppressed.Value = _previous;
        }
    }
}
