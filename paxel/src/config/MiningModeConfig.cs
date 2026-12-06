using System;
using ProtoBuf;

namespace paxel.src.config;

/// <summary>Stores mining mode settings and carries them across the network.</summary>
[ProtoContract]
public class MiningModeConfig
{
    [ProtoMember(1), System.ComponentModel.DefaultValue(true)] public bool Enabled = true;
    [ProtoMember(2), System.ComponentModel.DefaultValue(true)] public bool HighlightEnabled = true;
    [ProtoMember(3)] public int VeinRadius = 20;
    [ProtoMember(4)] public int VeinMaxBlocks = 256;

    /// <summary>Creates mining mode settings with default values.</summary>
    public MiningModeConfig() { }
    /// <summary>Copies saved settings and clamps vein limits to their supported ranges.</summary>
    public MiningModeConfig(MiningModeConfig? previous)
    {
        if (previous == null) return;
        Enabled = previous.Enabled;
        HighlightEnabled = previous.HighlightEnabled;
        VeinRadius = Math.Clamp(previous.VeinRadius, 1, 64);
        VeinMaxBlocks = Math.Clamp(previous.VeinMaxBlocks, 1, 4096);
    }
}
