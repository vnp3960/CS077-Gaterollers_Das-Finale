using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class UIButtonSounds : MonoBehaviour
{
    public AudioClip moveSound;
    [Range(0f, 1f)] public float moveVolume = 0.3f;

    public AudioClip clickSound;
    [Range(0f, 1f)] public float clickVolume = 0.5f;

    AudioSource moveSource;
    GameObject lastSelected;

    void Awake()
    {
        moveSource = gameObject.AddComponent<AudioSource>();
        moveSource.playOnAwake = false;
        moveSource.ignoreListenerPause = true;

        // Automatically attach click and mouse-hover sounds to all buttons, including inactive popups
        foreach (Button btn in GetComponentsInChildren<Button>(true))
        {
            Button capturedBtn = btn;
            capturedBtn.onClick.AddListener(PlayClick);

            EventTrigger trigger = capturedBtn.GetComponent<EventTrigger>();
            if (trigger == null)
                trigger = capturedBtn.gameObject.AddComponent<EventTrigger>();

            EventTrigger.Entry entry = new EventTrigger.Entry
            {
                eventID = EventTriggerType.PointerEnter
            };
            entry.callback.AddListener(_ => OnButtonHover(capturedBtn));
            trigger.triggers.Add(entry);
        }
    }

    void Start()
    {
        if (EventSystem.current != null)
            lastSelected = EventSystem.current.currentSelectedGameObject;
    }

    void Update()
    {
        if (EventSystem.current == null) return;

        GameObject current = EventSystem.current.currentSelectedGameObject;
        if (current != null && current != lastSelected)
        {
            if (lastSelected != null && current.GetComponent<Button>() != null && moveSound != null)
                moveSource.PlayOneShot(moveSound, moveVolume);
            lastSelected = current;
        }
    }

    void OnButtonHover(Button btn)
    {
        if (btn == null || !btn.interactable) return;

        if (moveSound != null && moveSource != null)
            moveSource.PlayOneShot(moveSound, moveVolume);

        // Keep keyboard selection synced with the hovered button without double-playing the sound
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != btn.gameObject)
        {
            lastSelected = btn.gameObject;
            EventSystem.current.SetSelectedGameObject(btn.gameObject);
        }
    }

    void PlayClick()
    {
        if (clickSound == null) return;

        // Persist briefly so clicking "Start" doesn't cut the sound off during scene load
        GameObject temp = new GameObject("UIClickAudio");
        DontDestroyOnLoad(temp);
        AudioSource s = temp.AddComponent<AudioSource>();
        s.clip = clickSound;
        s.volume = clickVolume;
        s.ignoreListenerPause = true;
        s.Play();
        Destroy(temp, clickSound.length + 0.1f);
    }
}