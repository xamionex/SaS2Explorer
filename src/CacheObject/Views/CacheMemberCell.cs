using SaS2Explorer.UI;
using Color = Common.Color;

namespace SaS2Explorer.CacheObject.Views;

/// <summary>Cell for cached members (fields, properties, methods, ctors) with an evaluate button.</summary>
public class CacheMemberCell : CacheObjectCell
{
    public CacheMember MemberOccupant => Occupant as CacheMember;

    public override void BuildUI()
    {
        base.BuildUI();

        // Wire the base row's Evaluate button (first slot in the button
        // strip). Do not create a second button: it would overlap Apply.
        EvaluateButton.OnClick += EvaluateClicked;
        EvaluateButton.GameObject.SetActive(false);

        // No argument widgets in this port; the holder stays hidden.
        EvaluateHolder?.SetActive(false);
    }

    protected virtual void EvaluateClicked()
    {
        this.MemberOccupant?.OnEvaluateClicked();
    }
}
