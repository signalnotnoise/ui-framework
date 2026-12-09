namespace UI_Framework;

/// <summary>UI-thread handle that requests native keyboard focus (and optional text selection) for one attached view.</summary>
public sealed class FocusHandle
{
    private readonly int threadId = Environment.CurrentManagedThreadId;
    private Action<bool?>? target;
    private bool pending;
    private bool pendingSelectAll;

    internal bool IsAttached => target is not null;

    /// <summary>Requests focus on the attached control, or queues the request until the control loads.</summary>
    public void RequestFocus(bool selectAll = false)
    {
        VerifyAccess();
        if (target is not null)
        {
            pending = false;
            pendingSelectAll = false;
            target(selectAll);
            return;
        }
        pending = true;
        pendingSelectAll = selectAll;
    }

    /// <summary>Cancels any queued focus request that has not yet delivered on load.</summary>
    public void ClearPending()
    {
        VerifyAccess();
        pending = false;
        pendingSelectAll = false;
        target?.Invoke(null);
    }

    internal void Attach(Action<bool?> nextTarget)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(nextTarget);
        target = nextTarget;
        if (!pending) return;
        var selectAll = pendingSelectAll;
        pending = false;
        pendingSelectAll = false;
        nextTarget(selectAll);
    }

    internal void Detach(Action<bool?> currentTarget)
    {
        VerifyAccess();
        if (ReferenceEquals(target, currentTarget)) target = null;
    }

    private void VerifyAccess()
    {
        if (Environment.CurrentManagedThreadId != threadId)
            throw new InvalidOperationException("FocusHandle must be accessed on the thread that created it.");
    }
}
