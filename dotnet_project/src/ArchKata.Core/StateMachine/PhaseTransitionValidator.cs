using ArchKata.Core.Enums;

namespace ArchKata.Core.StateMachine;

/// <summary>
/// Validates phase transitions according to the session workflow state machine.
/// </summary>
public class PhaseTransitionValidator
{
    /// <summary>
    /// Check if a phase transition can be triggered by the user.
    /// </summary>
    public static bool CanUserTriggerTransition(SessionPhase currentPhase)
    {
        return currentPhase switch
        {
            SessionPhase.Design => true,      // User can trigger Design → Review
            SessionPhase.Discussion => true,  // User can trigger Discussion → Revision
            SessionPhase.Revision => true,    // User can trigger Revision → Rating
            SessionPhase.Review => false,     // Interim phase (auto-advances)
            SessionPhase.Rating => false,     // Interim phase (auto-advances)
            SessionPhase.Complete => false,   // Final phase
            _ => false
        };
    }

    /// <summary>
    /// Get the next phase when user triggers a transition.
    /// </summary>
    public static SessionPhase GetNextPhase(SessionPhase currentPhase)
    {
        return currentPhase switch
        {
            SessionPhase.Design => SessionPhase.Review,
            SessionPhase.Discussion => SessionPhase.Revision,
            SessionPhase.Revision => SessionPhase.Rating,
            _ => throw new InvalidOperationException($"Cannot trigger transition from {currentPhase}")
        };
    }

    /// <summary>
    /// Get the phase after interim phase auto-completion.
    /// </summary>
    public static SessionPhase GetAutoAdvancePhase(SessionPhase currentPhase)
    {
        return currentPhase switch
        {
            SessionPhase.Review => SessionPhase.Discussion,
            SessionPhase.Rating => SessionPhase.Complete,
            _ => throw new InvalidOperationException($"Cannot auto-advance from {currentPhase}")
        };
    }

    /// <summary>
    /// Check if design updates are allowed in the current phase.
    /// </summary>
    public static bool CanUpdateDesign(SessionPhase currentPhase)
    {
        return currentPhase == SessionPhase.Design || currentPhase == SessionPhase.Revision;
    }

    /// <summary>
    /// Check if chat/discussion is allowed in the current phase.
    /// </summary>
    public static bool CanDiscuss(SessionPhase currentPhase)
    {
        return currentPhase == SessionPhase.Discussion;
    }

    /// <summary>
    /// Check if the phase is an interim phase that auto-advances.
    /// </summary>
    public static bool IsInterimPhase(SessionPhase phase)
    {
        return phase == SessionPhase.Review || phase == SessionPhase.Rating;
    }
}
