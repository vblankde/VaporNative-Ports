#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class VhSkillsPage : VhPage
{
    sealed class Row
    {
        public RectTransform Place;
        public Image Icon;
        public TMP_Text Name, Level, Bonus;
        public VhBar Boosted, Reached, Progress;
    }

    const float Scale = 2.78f, Spacing = 96f;

    readonly Transform _root;
    readonly SkillsDialog _game;
    readonly VhList _list;
    readonly List<Row> _rows = new List<Row>();
    readonly int _layer;
    ChangeCheck _check;

    public VhSkillsPage(InventoryGui game, Transform root, Rect place, int layer) : base("Skills", root, place)
    {
        _root = root;
        _game = game.m_skillsDialog;
        _layer = layer;
        Transform frame = _game.transform.Find("SkillsFrame");
        VhParts.Place(VhParts.Copy(frame.Find("bkg"), Page), new Rect(17f, 6f, place.width - 34f, place.height - 16f));
        var title = VhParts.Words(frame.Find("topic").GetComponent<TMP_Text>(), Page, new Rect(120f, 20f, place.width - 240f, 66f), 58f, TextAlignmentOptions.Center);
        title.text = Localization.instance.Localize("$inventory_skills");
        var inside = new Rect(44f, 98f, place.width - 88f, place.height - 138f);
        VhParts.Shade(frame.Find("Skills").GetComponent<Image>(), Page, inside);
        _list = new VhList(Page, new Rect(inside.x, inside.y + 6f, inside.width, inside.height - 12f));
    }

    public override float Interval => 1f;

    public override void Touch(DsGesture gesture, Vector2 point, Player player) => _list.Touch(gesture, _root, point);

    public override void Step(float seconds) => _list.Step(seconds);

    public override void Refresh(Player player)
    {
        Skills all = player.GetSkills();
        var skills = all.GetSkillList();
        foreach (var skill in skills)
        {
            _check.Add((int)skill.m_info.m_skill);
            _check.Add((int)skill.m_level);
            _check.Add(all.GetSkillLevel(skill.m_info.m_skill), 1f);
            _check.Add(skill.GetLevelPercentage(), 0.01f);
        }
        if (!_check.Changed()) return;
        while (_rows.Count < skills.Count) _rows.Add(NewRow(_rows.Count));
        for (int i = 0; i < _rows.Count; i++)
        {
            VhParts.Show(_rows[i].Place.gameObject, i < skills.Count);
            if (i < skills.Count) Fill(_rows[i], skills[i], all.GetSkillLevel(skills[i].m_info.m_skill));
        }
        _list.Fit(skills.Count * Spacing);
    }

    static void Fill(Row row, Skills.Skill skill, float level)
    {
        VhParts.Face(row.Icon, skill.m_info.m_icon);
        VhParts.Say(row.Name, Localization.instance.Localize("$skill_" + skill.m_info.m_skill.ToString().ToLower()));
        VhParts.Say(row.Level, ((int)skill.m_level).ToString());
        bool boosted = level != Mathf.Floor(skill.m_level);
        VhParts.Show(row.Bonus.gameObject, boosted);
        if (boosted) VhParts.Say(row.Bonus, (level - skill.m_level).ToString("+0"));
        row.Boosted.Set(level / 100f);
        row.Reached.Set(skill.m_level / 100f);
        row.Progress.Set(skill.GetLevelPercentage());
    }

    Row NewRow(int index)
    {
        var place = VhParts.Copy(_game.m_elementPrefab.transform, _list.Contents);
        VhParts.Scaled(place, new Vector2(20f, index * Spacing + 2f), Scale);
        VhParts.OnLayer(place, _layer);
        return new Row
        {
            Place = place,
            Icon = Utils.FindChild(place, "icon").GetComponent<Image>(),
            Name = Utils.FindChild(place, "name").GetComponent<TMP_Text>(),
            Level = Utils.FindChild(place, "leveltext").GetComponent<TMP_Text>(),
            Bonus = Utils.FindChild(place, "bonustext").GetComponent<TMP_Text>(),
            Boosted = new VhBar(Utils.FindChild(place, "levelbar_total").GetComponent<GuiBar>()),
            Reached = new VhBar(Utils.FindChild(place, "levelbar").GetComponent<GuiBar>()),
            Progress = new VhBar(Utils.FindChild(place, "currentlevel").GetComponent<GuiBar>()),
        };
    }
}
#endif
