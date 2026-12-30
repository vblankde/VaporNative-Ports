#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class DrItemCard
{
    const TooltipUI.TooltipMode Mode = TooltipUI.TooltipMode.HOVER;
    const float Scale = 1.3f;

    readonly TooltipUI _game;
    readonly RectTransform _original, _card;
    readonly VerticalLayoutGroup _rows;
    readonly List<ILayoutable> _sections = new List<ILayoutable>();

    bool _measured;

    public DrItemCard(Transform parent, Rect place)
    {
        _game = Object.FindObjectOfType<TooltipUI>(true);
        _original = DsPrivate.Get<RectTransform>(_game, "containerRect");
        _card = DrParts.Copy(_original, parent);
        _card.anchorMin = _card.anchorMax = _card.pivot = new Vector2(0f, 1f);
        _card.localScale = new Vector3(Scale, Scale, 1f);
        _card.anchoredPosition = new Vector2(place.x, -place.y);
        _rows = Twin<VerticalLayoutGroup>("verticalLayoutGroup");
        _card.gameObject.SetActive(false);
    }

    T Twin<T>(string name) where T : Component => DrParts.Twin(_original, _card, DsPrivate.Get<T>(_game, name));

    public void Show(SpatialItemInstance item)
    {
        _card.gameObject.SetActive(item != null);
        if (item == null) return;
        foreach (Transform section in _card) section.gameObject.SetActive(false);
        _sections.Clear();
        _measured = false;
        var data = item.GetItemData<SpatialItemData>();
        On(Twin<TooltipSectionHeader>("itemHeaderWithIcon")).Init<ItemData>(data, Mode);
        if (data.itemSubtype == ItemSubtype.FISH) On(Twin<TooltipSectionFishDetails>("fishDetails")).Init((FishItemInstance)item, Mode);
        if (data.itemType == ItemType.EQUIPMENT && data.itemSubtype != ItemSubtype.POT)
            On(Twin<TooltipSectionEquipmentDetails>("equipmentDetails")).Init(item, Mode);
        if (data.itemSubtype == ItemSubtype.ROD) On(Twin<TooltipSectionRodDetails>("rodDetails")).Init((RodItemData)data, item, Mode);
        if (data.itemSubtype == ItemSubtype.DREDGE) On(Twin<TooltipSectionDredgeDetails>("dredgeDetails")).Init((DredgeItemData)data, Mode);
        if (data.itemSubtype == ItemSubtype.ENGINE) On(Twin<TooltipSectionEngineDetails>("engineDetails")).Init((EngineItemData)data, item, Mode);
        if (data.itemSubtype == ItemSubtype.LIGHT) On(Twin<TooltipSectionLightDetails>("lightDetails")).Init((LightItemData)data, item, Mode);
        if (data.itemSubtype == ItemSubtype.POT || data.itemSubtype == ItemSubtype.NET)
            On(Twin<TooltipSectionDeployableDetails>("deployableDetails")).Init((DeployableItemData)data, item, Mode);
        if (data is DurableItemData durable) On(Twin<TooltipSectionDurabilityDetails>("durability")).Init(durable, item, Mode);
        if (data is GadgetItemData gadget) On(Twin<TooltipSectionGadgetDetails>("gadgetDetails")).Init(gadget, item, Mode);
        On(Twin<TooltipSectionDescription>("description")).Init<ItemData>(data, Mode);
        if (data.hasAdditionalNote) On(Twin<TooltipSectionAdditionalNote>("additionalNote")).Init<ItemData>(data, Mode);
    }

    public void Settle()
    {
        if (!_card.gameObject.activeSelf || _rows.enabled && _measured) return;
        if (_measured) _rows.enabled = true;
        else if (_sections.TrueForAll(section => section.IsLayedOut))
        {
            _measured = true;
            _rows.enabled = false;
        }
    }

    T On<T>(T section) where T : Component, ILayoutable
    {
        section.gameObject.SetActive(true);
        _sections.Add(section);
        return section;
    }
}
#endif
