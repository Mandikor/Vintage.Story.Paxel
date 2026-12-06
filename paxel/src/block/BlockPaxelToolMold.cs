using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace paxel.src.block;

public class BlockPaxelToolMold : BlockToolMold
{
    public override string GetItemDescText() => Attributes?["breaksWhenFilled"].AsBool() == false
        ? "<br><br>" + Lang.Get("paxel:paxelmold-reusable-description")
        : base.GetItemDescText();
}
