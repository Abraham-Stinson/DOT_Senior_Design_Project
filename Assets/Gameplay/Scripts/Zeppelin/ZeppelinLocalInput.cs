using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(ZeppelinMotor))]
public class ZeppelinLocalInput : MonoBehaviour
{
    public enum ControlScheme
    {
        WASD,
        ArrowKeys
    }

    [SerializeField] private ControlScheme controls =
        ControlScheme.WASD;

    [System.Flags]
    internal enum Direction { None = 0, Up = 1, Down = 2, Left = 4, Right = 8 }

    private ZeppelinMotor motor;
    private Direction heldWasd, heldArrows;
    internal bool CampaignDirectionalInput { get; set; }

    private void Awake()
    {
        motor = GetComponent<ZeppelinMotor>();
    }

    private void OnEnable()
    {
        if (!CampaignDirectionalInput) return;
        // Keys carried across a dock or UI transition must be released before steering.
        heldWasd = ReadDirections(false);
        heldArrows = ReadDirections(true);
    }

    private void Update()
    {
        var wasd = CampaignDirectionalInput || controls == ControlScheme.WASD ? ReadDirections(false) : Direction.None;
        var arrows = CampaignDirectionalInput || controls == ControlScheme.ArrowKeys ? ReadDirections(true) : Direction.None;
        heldWasd &= wasd;
        heldArrows &= arrows;
        motor.SetMoveInput(ToVector((wasd & ~heldWasd) | (arrows & ~heldArrows)));
    }

    internal static Vector2 ToVector(Direction directions) =>
        new(Axis(directions, Direction.Right, Direction.Left), Axis(directions, Direction.Up, Direction.Down));

    private static int Axis(Direction movement, Direction positive, Direction negative) =>
        ((movement & positive) != 0 ? 1 : 0) - ((movement & negative) != 0 ? 1 : 0);

#if ENABLE_INPUT_SYSTEM
    internal static Direction ReadDirections(Keyboard keyboard, bool arrows, bool pressedThisFrame = false)
    {
        if (keyboard == null) return Direction.None;
        if (pressedThisFrame)
            return arrows
                ? Pressed(keyboard.upArrowKey.wasPressedThisFrame, keyboard.downArrowKey.wasPressedThisFrame,
                    keyboard.leftArrowKey.wasPressedThisFrame, keyboard.rightArrowKey.wasPressedThisFrame)
                : Pressed(keyboard.wKey.wasPressedThisFrame, keyboard.sKey.wasPressedThisFrame,
                    keyboard.aKey.wasPressedThisFrame, keyboard.dKey.wasPressedThisFrame);
        return arrows
            ? Pressed(keyboard.upArrowKey.isPressed, keyboard.downArrowKey.isPressed,
                keyboard.leftArrowKey.isPressed, keyboard.rightArrowKey.isPressed)
            : Pressed(keyboard.wKey.isPressed, keyboard.sKey.isPressed,
                keyboard.aKey.isPressed, keyboard.dKey.isPressed);
    }
#endif

    internal static Direction ReadDirections(bool arrows)
    {
#if ENABLE_INPUT_SYSTEM
        return ReadDirections(Keyboard.current, arrows);
#elif ENABLE_LEGACY_INPUT_MANAGER
        return arrows
            ? Pressed(Input.GetKey(KeyCode.UpArrow), Input.GetKey(KeyCode.DownArrow),
                Input.GetKey(KeyCode.LeftArrow), Input.GetKey(KeyCode.RightArrow))
            : Pressed(Input.GetKey(KeyCode.W), Input.GetKey(KeyCode.S),
                Input.GetKey(KeyCode.A), Input.GetKey(KeyCode.D));
#else
        return Direction.None;
#endif
    }

    private static Direction Pressed(bool up, bool down, bool left, bool right) =>
        (up ? Direction.Up : Direction.None) |
        (down ? Direction.Down : Direction.None) |
        (left ? Direction.Left : Direction.None) |
        (right ? Direction.Right : Direction.None);

    private void OnDisable()
    {
        if (motor != null)
            motor.SetMoveInput(Vector2.zero);
    }
}
