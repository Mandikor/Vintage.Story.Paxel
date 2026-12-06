using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace paxel.src.block;

/// <summary>Adds a localized description for reusable Paxel tool molds.</summary>
public class BlockPaxelToolMold : BlockToolMold
{
    /// <summary>Returns reuse instructions for reusable molds and the standard description for single-use molds.</summary>
    public override string GetItemDescText() => Attributes?["breaksWhenFilled"].AsBool() == false
        ? "<br><br>" + Lang.Get("paxel:paxelmold-reusable-description")
        : base.GetItemDescText();
}
