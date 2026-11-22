namespace AutonomousFactories.Components;

[AddTemplateModule2(typeof(AutonomousFactorySpec))]
public class AutonomousFactoryAnimator(EventBus events, NonlinearAnimationManager animations)
    : TickableComponent, IAwakableComponent, IInitializableEntity, IFinishedStateListener
{
    AutonomousFactoryProcessor processor = null!;
    AutonomousFactoryComponent factory = null!;
    IAnimator? animator;
    ParticlesRunner? smoke;
    bool started;
    bool listening;
    bool shown;

    public void Awake()
    {
        processor = GetComponent<AutonomousFactoryProcessor>();
        factory = GetComponent<AutonomousFactoryComponent>();
        animator = GetComponentInChildren<IAnimator>(includeInactive: true);
        if (animator is not null)
        {
            animator.Enabled = false;
        }

        DisableComponent();
    }

    public void InitializeEntity()
    {
        animator ??= GetComponentInChildren<IAnimator>(includeInactive: true);
        if (TryGetComponent<AutonomousFactoryAnimatorSpec>(out var spec)
            && !spec.AttachmentIds.IsDefaultOrEmpty
            && TryGetComponent<ParticlesCache>(out var cache))
        {
            List<string> ids = [];
            foreach (var id in spec.AttachmentIds)
            {
                if (id is { Length: > 0 })
                {
                    ids.Add(id);
                }
            }

            if (ids.Count > 0)
            {
                smoke = cache.GetParticlesRunner(ids);
                smoke.Stop();
            }
        }

        started = true;
        if (factory.IsFinished)
        {
            Begin();
        }
    }

    public void OnEnterFinishedState()
    {
        if (!started) { return; }

        Begin();
    }

    public void OnExitFinishedState()
    {
        Unlisten();
        DisableComponent();
        Show(working: false);
    }

    public override void Tick() => Apply();

    [OnEvent]
    public void OnSpeedChanged(CurrentSpeedChangedEvent _) => Apply();

    void Begin()
    {
        Listen();
        EnableComponent();
        Apply();
    }

    void Listen()
    {
        if (listening) { return; }

        listening = true;
        events.Register(this);
    }

    void Unlisten()
    {
        if (!listening) { return; }

        listening = false;
        events.Unregister(this);
    }

    void Apply()
    {
        // One shared piston clip. It runs only while the processor has a recipe and is advancing it.
        var working = processor.ActiveRecipeId is not null && factory.Mechanical.ActiveAndPowered;
        if (animator is not null)
        {
            animator.Enabled = working;
            if (working)
            {
                animator.Speed = animations.SpeedMultiplier;
            }
        }

        Show(working);
    }

    void Show(bool working)
    {
        if (working == shown) { return; }

        shown = working;
        if (smoke is null) { return; }

        if (working)
        {
            smoke.Play();
        }
        else
        {
            smoke.Stop();
        }
    }
}
