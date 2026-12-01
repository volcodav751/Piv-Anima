using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Image), typeof(Button))]
public class AudioSettingsSwitch : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    public enum AudioType
    {
        Music,
        SFX
    }

    [Header("Settings")]
    [SerializeField] private AudioType audioType;
    [SerializeField] private bool enabledByDefault = true;

    [Header("Off Sprites")]
    [SerializeField] private Sprite offNormal;
    [SerializeField] private Sprite offHover;
    [SerializeField] private Sprite offPressed;

    [Header("On Sprites")]
    [SerializeField] private Sprite onNormal;
    [SerializeField] private Sprite onHover;
    [SerializeField] private Sprite onPressed;

    private Image switchImage;

    private bool isOn;
    private bool isHovered;
    private bool isPressed;

    private string SettingsKey =>
        audioType == AudioType.Music
            ? "MusicEnabled"
            : "SFXEnabled";

    private void Awake()
    {
        switchImage = GetComponent<Image>();
    }

    private void OnEnable()
    {
        isHovered = false;
        isPressed = false;

        isOn = PlayerPrefs.GetInt(
            SettingsKey,
            enabledByDefault ? 1 : 0
        ) == 1;

        UpdateVisual();
    }

    public void ToggleAudio()
    {
        isOn = !isOn;

        PlayerPrefs.SetInt(
            SettingsKey,
            isOn ? 1 : 0
        );

        PlayerPrefs.Save();

        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (isOn)
        {
            switchImage.sprite = isPressed
                ? onPressed
                : isHovered ? onHover : onNormal;
        }
        else
        {
            switchImage.sprite = isPressed
                ? offPressed
                : isHovered ? offHover : offNormal;
        }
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
        isPressed = false;
        UpdateVisual();
    }
}