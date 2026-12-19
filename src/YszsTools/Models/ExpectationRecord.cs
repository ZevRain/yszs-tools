using System.ComponentModel;
using System.Text.Json.Serialization;

namespace YszsTools.Models;

public sealed class ExpectationRecord : INotifyPropertyChanged
{
    private int _index;
    private string _remark = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string PhysicPanel { get; set; } = "0";

    public string CritRate { get; set; } = "0";

    public string CritDmg { get; set; } = "0";

    public string PveDmg { get; set; } = "0";

    public string CopyDmg { get; set; } = "0";

    public bool IsChangka { get; set; }

    public bool IsNurseWind { get; set; }

    public bool IsNurse3Fire { get; set; }

    public string NurseMagic { get; set; } = "23000";

    public bool IsNurseUlt { get; set; }

    public string NurseUltBuff { get; set; } = "100";

    public bool IsDefaultBuff { get; set; }

    public string DamageUp { get; set; } = "0";

    public string Result { get; set; } = "0.00";

    public string Remark
    {
        get => _remark;
        set
        {
            if (_remark == value)
                return;

            _remark = value ?? string.Empty;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Remark)));
        }
    }

    [JsonIgnore]
    public int Index
    {
        get => _index;
        set
        {
            if (_index == value)
                return;

            _index = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Index)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IndexLabel)));
        }
    }

    [JsonIgnore]
    public string IndexLabel => Index.ToString();

    [JsonIgnore]
    public string Details
    {
        get
        {
            var physicPanel = DisplayOr(PhysicPanel, "0");
            var critRate = DisplayOr(CritRate, "0");
            var critDmg = DisplayOr(CritDmg, "0");
            var pveDmg = DisplayOr(PveDmg, "0");
            var copyDmg = DisplayOr(CopyDmg, "0");
            var nurseMagic = DisplayOr(NurseMagic, "23000");
            var nurseUltBuff = DisplayOr(NurseUltBuff, "100");
            var damageUp = DisplayOr(DamageUp, "0");

            return $"物理面板：{physicPanel}\n" +
                   $"暴击率：{critRate}%（奶妈风：{(IsNurseWind ? "+10%" : "无")}）\n" +
                   $"爆伤：{critDmg}%\n" +
                   $"PVE 增伤：{pveDmg}%\n" +
                   $"副本伤害：{copyDmg}%\n" +
                   $"刹长卡：{(IsChangka ? "开启" : "关闭")}\n" +
                   $"奶妈风：{(IsNurseWind ? "开启" : "关闭")}\n" +
                   $"奶妈 3 火：{(IsNurse3Fire ? "开启" : "关闭")}（法强：{nurseMagic}）\n" +
                   $"奶妈大招：{(IsNurseUlt ? "开启" : "关闭")}（增益：{nurseUltBuff}%）\n" +
                   $"默认增伤：{(IsDefaultBuff ? "开启" : "关闭")}（提升：{damageUp}%）";
        }
    }

    private static string DisplayOr(string? value, string fallback) =>
        string.IsNullOrWhiteSpace(value) ? fallback : value;
}
