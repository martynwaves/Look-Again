// Switches for testing, all in one place: each turns off or skips past part of the game. Left as they come, or with no such object in the scene, the game plays as normal.

using UnityEngine;

public class TestSwitches : MonoBehaviour
{
    static TestSwitches instance;

    [Tooltip("Whether the spectral camera's lens fogs over with static after being held up a while. Works while playing too.")]
    [SerializeField] bool lensFogs = true;

    [Tooltip("Whether the evil spirit appears at all. Off, its orb still appears and forms again as usual. Works while playing too.")]
    [SerializeField] bool spiritAppears = true;

    [Tooltip("Starts the game with every vase back in place and the painting already down, so the spirit comes straight away.")]
    [SerializeField] bool startVasesSolved;

    [Tooltip("Starts the game with the lever book already pulled and the corridor door standing open, the vases solved too.")]
    [SerializeField] bool startLeverPulled;

    public static bool LensFogs => instance == null || instance.lensFogs;
    public static bool SpiritAppears => instance == null || instance.spiritAppears;
    public static bool StartVasesSolved => instance != null && instance.startVasesSolved;
    public static bool StartLeverPulled => instance != null && instance.startLeverPulled;

    // Before anything starts, so the start-of-game switches are read in time
    void Awake() => instance = this;

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
