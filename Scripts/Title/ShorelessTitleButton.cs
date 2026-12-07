using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ShorelessTitleButton : Button
{
    const float FocusFadeSeconds = .22f;
    const float EntranceRise = 25f;
    public Image lettering;
    public Image brackets;
    public Sprite normal;
    public Sprite selected;

    CanvasGroup entrance;
    Image selectedLettering;
    Vector2 restingPosition;
    float focus;
    float targetFocus;

    void InitializeVisuals()
    {

        restingPosition = ((RectTransform)transform).anchoredPosition;
        if (!TryGetComponent(out entrance)) entrance = gameObject.AddComponent<CanvasGroup>();
        selectedLettering = Instantiate(lettering, lettering.transform.parent, false);
        selectedLettering.name = "Focused lettering";
        selectedLettering.transform.SetSiblingIndex(lettering.transform.GetSiblingIndex() + 1);
        selectedLettering.sprite = selected;
        lettering.sprite = normal;
        brackets.enabled = true;
        PaintFocus();
    }

    public void SetEntrance(float progress)
    {
        if (!entrance) InitializeVisuals();
        float p = Mathf.Clamp01(progress);
        entrance.alpha = Mathf.SmoothStep(0f, 1f, p);
        float rise = 1f - Mathf.Pow(1f - p, 3f);
        ((RectTransform)transform).anchoredPosition = restingPosition - Vector2.up * (EntranceRise * (1f - rise));
    }

    public override void OnPointerEnter(PointerEventData eventData)
    {
        base.OnPointerEnter(eventData);
        if (IsInteractable()) Select();
    }

    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        targetFocus = state == SelectionState.Selected || state == SelectionState.Pressed ? 1f : 0f;
        if (!instant || !selectedLettering) return;
        focus = targetFocus;
        PaintFocus();
    }

    void LateUpdate()
    {
        if (!entrance || Mathf.Approximately(focus, targetFocus)) return;
        focus = Mathf.MoveTowards(focus, targetFocus, Time.unscaledDeltaTime / FocusFadeSeconds);
        PaintFocus();
    }

    void PaintFocus()
    {
        float amount = Mathf.SmoothStep(0f, 1f, focus);
        lettering.color = WithAlpha(lettering.color, 1f - amount);
        selectedLettering.color = WithAlpha(selectedLettering.color, amount);
        brackets.color = WithAlpha(brackets.color, amount);
    }

    static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
