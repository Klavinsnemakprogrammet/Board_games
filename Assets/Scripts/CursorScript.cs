using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CursorScript : MonoBehaviour
{
    public Texture2D[] cursor;

    private void Start()
    {
        DefaultCursor();
        AttachButtonCursorEffects();
    }

    public void DefaultCursor()
    {
        Cursor.SetCursor(cursor[0], Vector2.zero, CursorMode.ForceSoftware);
    }
    public void OnButtonCursor()
    {
        Cursor.SetCursor(cursor[1], Vector2.zero, CursorMode.ForceSoftware);
    }
    public void ClickedButtonCursor()
    {
        Cursor.SetCursor(cursor[2], Vector2.zero, CursorMode.ForceSoftware);
    }
    public void OnPropCursor()
    {
        Cursor.SetCursor(cursor[3], Vector2.zero, CursorMode.ForceSoftware);
    }
    public void AttentionCursor()
    {
        Cursor.SetCursor(cursor[4], Vector2.zero, CursorMode.ForceSoftware);
    }

    private void AttachButtonCursorEffects()
    {
        foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            EventTrigger eventTrigger = button.GetComponent<EventTrigger>();
            if (eventTrigger == null)
            {
                eventTrigger = button.gameObject.AddComponent<EventTrigger>();
            }

            if (eventTrigger.triggers == null)
            {
                eventTrigger.triggers = new List<EventTrigger.Entry>();
            }

            AddButtonEvent(eventTrigger, EventTriggerType.PointerEnter, _ => OnButtonCursor());
            AddButtonEvent(eventTrigger, EventTriggerType.PointerExit, _ => DefaultCursor());
            AddButtonEvent(eventTrigger, EventTriggerType.PointerDown, _ => ClickedButtonCursor());
            AddButtonEvent(eventTrigger, EventTriggerType.PointerUp, _ => OnButtonCursor());
        }
    }

    private static void AddButtonEvent(
        EventTrigger eventTrigger,
        EventTriggerType eventType,
        UnityEngine.Events.UnityAction<BaseEventData> callback)
    {
        EventTrigger.Entry entry = new EventTrigger.Entry
        {
            eventID = eventType
        };
        entry.callback.AddListener(callback);
        eventTrigger.triggers.Add(entry);
    }
}
