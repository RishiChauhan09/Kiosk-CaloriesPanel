using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;

public class CursorPointer : MonoBehaviour
{
    [Header("Cursor")]
    public RectTransform cursorRect;
    public RectTransform canvasRect;
    public GraphicRaycaster raycaster;
    public EventSystem eventSystem;

    [Header("References")]
    [SerializeField] private Animator animator;

    [Header("Hover Settings")]
    [SerializeField] private float hoverDuration = 3f;
    [SerializeField] private Image myimg;
    [SerializeField] private Sprite idleimg;
    [SerializeField] private Sprite selectedimg;
    [SerializeField] private GameObject GrillImg;
    public Image handsliderfillimg;

    [Header("Cursor Movement")]
    [SerializeField] private float cursorLerpSpeed = 15f;

    [Header("Testing")]
    [SerializeField] private bool istesting;

    private GameObject currentHoverTarget;
    private IHoverInteractable currentInteractable;

    private float hoverTimer;
    private bool hasActivatedCurrent;

    private PointerEventData pointerData;
    private readonly List<RaycastResult> raycastResults = new();

    private void Awake()
    {
        if (eventSystem == null)
            eventSystem = FindAnyObjectByType<EventSystem>();
            
        pointerData = new PointerEventData(eventSystem);
    }

    private void Update()
    {
        if (istesting)
        {
            Vector2 mousePos = new Vector2(Input.mousePosition.x / Screen.width, Input.mousePosition.y / Screen.height);
            TakeInput(mousePos.x, mousePos.y);
            return;
        }
    }

    public void TakeInput(float x, float y)
    {
        pointerData.position = new Vector2(
            Screen.width * x,
            Screen.height * y
        );

        UpdateCursorPosition(new Vector2(x, y));
    }

    void UpdateCursorPosition(Vector2 normalizedPos)
    {
        Vector2 targetPosition = new Vector2(
            normalizedPos.x * canvasRect.rect.width - canvasRect.rect.width * 0.5f,
            normalizedPos.y * canvasRect.rect.height - canvasRect.rect.height * 0.5f
        );

        cursorRect.anchoredPosition = Vector2.Lerp(
            cursorRect.anchoredPosition,
            targetPosition,
            cursorLerpSpeed * Time.deltaTime
        );

        UpdateHoverTarget();
        UpdateDwell();
    }

    private void UpdateHoverTarget()
    {
        raycastResults.Clear();
        raycaster.Raycast(pointerData, raycastResults);

        GameObject hitObject = raycastResults.Count > 0
            ? raycastResults[0].gameObject
            : null;

        if (hitObject == currentHoverTarget)
        {
            return;
        }

        // Exit previous object
        currentInteractable?.OnHoverExit();
        currentInteractable?.OnHoverProgress(0f);
        Canceled();

        // Reset timer and activation state
        currentHoverTarget = hitObject;
        currentInteractable = null;
        hoverTimer = 0f;
        hasActivatedCurrent = false;

        // Empty space: nothing to hover over
        if (hitObject == null)
            return;

        // Find interactable on the hit object or its parent
        IHoverInteractable interactable = hitObject.GetComponentInParent<IHoverInteractable>();

        if (interactable == null)
            return;

        currentInteractable = interactable;
        currentInteractable.OnHoverEnter();
        Hovering();
    }

    private void UpdateDwell()
    {
        // No interactable object: reset timer
        if (currentInteractable == null)
        {
            hoverTimer = 0f;
            return;
        }

        // Already activated: don't activate again
        if (hasActivatedCurrent)
            return;


        // Count hover time
        hoverTimer += Time.deltaTime;

        float progress = Mathf.Clamp01(hoverTimer / hoverDuration);
        currentInteractable.OnHoverProgress(progress);
        handsliderfillimg.fillAmount = progress;

        // Activate after 3 seconds
        if (hoverTimer >= hoverDuration)
        {
            hasActivatedCurrent = true;
            currentInteractable.OnHoverActivated();
            Canceled();
        }
    }

    public void Hovering()
    {
        if (animator != null)
            animator.Play("GrabLoad");
    }

    public void Selected()
    {
        if (myimg != null)
            myimg.sprite = selectedimg;
    }

    public void Canceled()
    {
        if (animator != null)
            animator.Play("HandToNormal");

        DisableGrill();

        if (myimg != null)
            myimg.sprite = idleimg;
    }

    public void EnableGrill()
    {
        GrillImg.SetActive(true);
        handsliderfillimg.gameObject.SetActive(true);
        handsliderfillimg.fillAmount = 0f;
    }

    public void DisableGrill()
    {
        GrillImg.SetActive(false);
        handsliderfillimg.gameObject.SetActive(false);
        handsliderfillimg.fillAmount = 0f;
    }

    public void SetActiveCanvas(RectTransform newCanvasRect, GraphicRaycaster newRaycaster)
    {
        canvasRect = newCanvasRect;
        raycaster = newRaycaster;

        cursorRect.SetParent(canvasRect, false);

        currentInteractable?.OnHoverExit();
        currentInteractable?.OnHoverProgress(0f);

        currentHoverTarget = null;
        currentInteractable = null;
        hoverTimer = 0f;
        hasActivatedCurrent = false;
    }
}
