using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Image), typeof(Button))]
public class FullscreenSwitch : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    [Header("Off Sprites")]
    [SerializeField] private Sprite offNormal;
    [SerializeField] private Sprite offHover;
    [SerializeField] private Sprite offPressed;

    [Header("On Sprites")]
    [SerializeField] private Sprite onNormal;
    [SerializeField] private Sprite onHover;
    [SerializeField] private Sprite onPressed;

    private const string FullscreenKey = "Fullscreen";

    private Image switchImage;

    private bool isFullscreen;
    private bool isHovered;
    private bool isPressed;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void LoadFullscreenSettings()
    {
        bool fullscreen =
            PlayerPrefs.GetInt(FullscreenKey, 1) == 1;

        Screen.fullScreenMode = fullscreen
            ? FullScreenMode.FullScreenWindow
            : FullScreenMode.Windowed;
    }

    private void Awake()
    {
        switchImage = GetComponent<Image>();
    }

    private void OnEnable()
    {
        isFullscreen =
            PlayerPrefs.GetInt(FullscreenKey, 1) == 1;

        isHovered = false;
        isPressed = false;

        UpdateVisual();
    }

    public void ToggleFullscreen()
    {
        isFullscreen = !isFullscreen;

        Screen.fullScreenMode = isFullscreen
            ? FullScreenMode.FullScreenWindow
            : FullScreenMode.Windowed;

        PlayerPrefs.SetInt(
            FullscreenKey,
            isFullscreen ? 1 : 0
        );

        PlayerPrefs.Save();

        UpdateVisual();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        UpdateVisual();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;

        UpdateVisual();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        isPressed = true;
        UpdateVisual();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        isPressed = false;
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (isFullscreen)
        {
            switchImage.sprite = isPressed
                ? onPressed
                : isHovered
                    ? onHover
                    : onNormal;
        }
        else
        {
            switchImage.sprite = isPressed
                ? offPressed
                : isHovered
                    ? offHover
                    : offNormal;
        }
    }
}