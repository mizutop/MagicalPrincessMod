using System;
using System.Collections.Generic;
using MizuofCheatMod.Utils;
using UnityEngine;

namespace MizuofCheatMod.UI
{
	internal static class TabItems
	{
		private static string _search = string.Empty;
		private const int PageSize = 50;
		private static readonly List<(Dyn Item, string Name)> Matches = new List<(Dyn, string)>();
		private static int _page;
		private static int _requestedPage;
		private static Vector2 _scroll;
		private static object _clearTarget;
		private static string _batchStatus = string.Empty;
		private static bool _itemsReady;
		private static int _categoryFilter; // 0=全部 1=道具 2=衣服 3=武器防具 4=送礼用 5=重要

		private static readonly string[] CategoryLabels = {
			"全部", "道具", "衣服", "武器防具", "送礼用", "重要"
		};

		// ItemCategory 枚举值: CONSUME=0, UNCONSUME=1, RECIPE=2, WEAR=3, WEAPON=4, ARMOUR=5, IMPORTANT=6
		private static readonly int[][] CategoryMaps = {
			new[]{0,1,2,3,4,5,6}, // 全部
			new[]{0,1,2},         // 道具 (CONSUME/UNCONSUME/RECIPE)
			new[]{3},             // 衣服 (WEAR)
			new[]{4,5},           // 武器防具 (WEAPON/ARMOUR)
			null,                 // 送礼用 (特殊: gift字段非空)
			new[]{6}             // 重要 (IMPORTANT)
		};

		internal static void Render()
		{
			ModMenu.Section("物品编辑");
			Dyn items = GameReflect.MyData.O("itemDataList");
			if (_clearTarget != null && !ReferenceEquals(_clearTarget, items.Obj))
			{
				_clearTarget = null;
				_batchStatus = string.Empty;
			}

			ModMenu.TwoCol(() => ModMenu.Card(() =>
			{
				RenderFilters();
				RenderItemList(items);
			}), () =>
			{
				ModMenu.Card(RenderOutfitUnlock);
				ModMenu.Card(() => RenderBatchActions(items));
				ModMenu.Card(RenderShopOptions);
			}, 550, 310);
		}

		private static void RenderFilters()
		{
			GUILayout.BeginHorizontal();
			ModMenu.BoldLabel("名称或 ID");
			string search = GUILayout.TextField(_search, GUIStyleBuilder.TextField,
				GUILayout.ExpandWidth(true), GUILayout.Height(22));
			if (ModMenu.RoseBtn("清空", 48)) search = string.Empty;
			if (search != _search)
			{
				_search = search;
				GoToPage(0);
			}
			GUILayout.EndHorizontal();

			ModMenu.Gap(6);
			GUILayout.BeginHorizontal();
			for (int i = 0; i < CategoryLabels.Length; i++)
			{
				if (GUILayout.Button(CategoryLabels[i],
					i == _categoryFilter ? GUIStyleBuilder.TabActive : GUIStyleBuilder.TabNormal,
					GUILayout.Height(24)) && i != _categoryFilter)
				{
					_categoryFilter = i;
					GoToPage(0);
				}
			}
			GUILayout.EndHorizontal();
			ModMenu.Gap(8);
		}

		private static string _outfitStatus = string.Empty;
		private static bool _outfitGalleryPending;

		private static void RenderOutfitUnlock()
		{
			ModMenu.BoldLabel("女儿服装");
			ModMenu.Gap(6);
			var data = GameReflect.MyData.Obj as MyData;
			bool enabled = GUI.enabled;
			GUI.enabled = enabled && data != null && data.isInited && data.itemDataList != null &&
				data.configData?.flagItemGettedGlobal != null;
			if (ModMenu.GoldBtn("解锁全部服装", 150))
			{
				int total = 0;
				int newlyOwned = 0;

				foreach (ItemData item in data.itemDataList)
				{
					if (item?.data == null || item.category != ItemCategory.WEAR) continue;
					total++;
					if (item.data.count < 1)
					{
						item.data.count = 1;
						newlyOwned++;
					}
					if (!data.IsReadItemGettedFlagGlobal(item.itemId))
					{
						data.AddItemGettedFlagGlobal(item.itemId);
						_outfitGalleryPending = true;
					}
				}
				bool gallerySaved = total > 0 && (!_outfitGalleryPending || data.ConfigSave());
				_outfitStatus = total == 0 ? "当前存档没有服装数据。" :
					$"共 {total} 件，新增 {newlyOwned} 件。请保存当前存档。";
				if (gallerySaved) _outfitGalleryPending = false;
				if (total > 0 && !gallerySaved) _outfitStatus += " 服装图鉴写入失败。";
			}
			GUI.enabled = enabled;
			ModMenu.Label(_outfitStatus);
		}

		private static void RenderShopOptions()
		{
			ModMenu.BoldLabel("商店设置");
			ModMenu.Gap(8);
			RenderShopToggle("item_max_sell", "售价 ×10");
			RenderShopToggle("item_free_shop", "免费购买");
			RenderShopToggle("shop_all_items", "武器店／服装店全货单");
		}

		private static void RenderShopToggle(string key, string label)
		{
			bool active = FeatureRegistry.IsEnabled(key);
			if (ModMenu.Toggle(label, active, string.Empty))
				FeatureRegistry.SetEnabled(key, !active);
			ModMenu.Gap(4);
		}

		private static void RenderBatchActions(Dyn items)
		{
			ModMenu.BoldLabel("批量操作");
			ModMenu.Label("补齐只添加缺少的物品。");
			ModMenu.Gap(8);

			bool enabled = GUI.enabled;
			GUI.enabled = enabled && items && items.Count > 0;
			GUILayout.BeginHorizontal();
			if (ModMenu.GoldBtn("补齐缺少物品", 122))
			{
				_clearTarget = null;
				int added = 0;
				for (int i = 0; i < items.Count; i++)
				{
					Dyn item = items[i];
					Dyn data = item.O("data");
					if (!data || data.I("count") > 0) continue;
					GameMethodResolver.SetItemCount(item, 1);
					if (data.I("count") == 1) added++;
				}
				_batchStatus = $"已补齐 {added} 件物品。";
			}
			if (ModMenu.RoseBtn("全部设为 99", 115))
			{
				_clearTarget = null;
				SetAllCounts(items, 99);
			}
			GUILayout.EndHorizontal();
			ModMenu.Gap(8);
			bool confirming = _clearTarget != null;
			GUILayout.BeginHorizontal();
			if (ModMenu.CoralBtn(confirming ? "确认清空" : "清空全部物品", 150))
			{
				if (confirming)
				{
					_clearTarget = null;
					SetAllCounts(items, 0);
				}
				else
				{
					_clearTarget = items.Obj;
					_batchStatus = "确认后，当前物品数量将全部归零。";
				}
			}
			GUI.enabled = enabled && confirming;
			if (ModMenu.RoseBtn("取消", 50))
			{
				_clearTarget = null;
				_batchStatus = string.Empty;
			}
			GUI.enabled = enabled;
			GUILayout.EndHorizontal();
			ModMenu.Label(_batchStatus);
		}

		private static void SetAllCounts(Dyn items, int count)
		{
			int updated = 0;
			for (int i = 0; i < items.Count; i++)
			{
				Dyn item = items[i];
				if (!item || !item.O("data")) continue;
				GameMethodResolver.SetItemCount(item, count);
				if (item.O("data").I("count") == count) updated++;
			}
			_batchStatus = $"{updated} / {items.Count} 件数量为 {count}";
		}

		private static void GoToPage(int page)
		{
			_requestedPage = page;
		}

		private static void RenderItemList(Dyn items)
		{
			// IMGUI 的布局与交互事件使用同一批行。
			if (Event.current.type == EventType.Layout)
			{
				Matches.Clear();
				_itemsReady = items;
				string term = _search.Trim();
				int[] allowed = CategoryMaps[_categoryFilter];
				var language = (GameReflect.MyData.Obj as MyData)?.LangMixDataSO;
				for (int i = 0; _itemsReady && i < items.Count; i++)
				{
					Dyn item = items[i];
					if (!item) continue;
					if (allowed == null && string.IsNullOrEmpty(item.S("gift"))) continue;
					if (_categoryFilter != 0 && allowed != null && Array.IndexOf(allowed, item.I("category")) < 0) continue;
					int id = item.I("itemId");
					string original = item.S("name") ?? string.Empty;
					string key = item.S("nameKey");
					int index = language?.keys?.IndexOf(key) ?? -1;
					string name = index >= 0 && language.langZhCN != null && index < language.langZhCN.Count
						? language.langZhCN[index] : null;
					if (string.IsNullOrWhiteSpace(name) || name == key) name = original;
					string english = index >= 0 && language.langEN != null && index < language.langEN.Count
						? language.langEN[index] : null;
					if (name.IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0 &&
						original.IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0 &&
						(english ?? string.Empty).IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0 &&
						id.ToString() != term && id.ToString("D3") != term)
						continue;
					Matches.Add((item, name));
				}
				int maxPage = Math.Max(0, (Matches.Count - 1) / PageSize);
				int page = Math.Min(_requestedPage, maxPage);
				if (page != _page) _scroll = Vector2.zero;
				_page = _requestedPage = page;
			}

			int pageCount = Math.Max(1, (Matches.Count + PageSize - 1) / PageSize);

			_scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(325));
			if (!_itemsReady) ModMenu.Label("进入存档后可编辑物品。");
			else if (Matches.Count == 0) ModMenu.Label("没有符合当前筛选条件的物品。");

			int end = Math.Min((_page + 1) * PageSize, Matches.Count);
			for (int i = _page * PageSize; i < end; i++)
			{
				var row = Matches[i];
				Dyn item = row.Item;
				int count = item.O("data").I("count");
				GUILayout.BeginHorizontal();
				ModMenu.Label("#" + item.I("itemId").ToString("D3") + " " + row.Name);
				GUILayout.FlexibleSpace();
				GUILayout.Label("×" + count, GUIStyleBuilder.ValueText, GUILayout.Width(54));
				bool canRemove = GUI.enabled;
				GUI.enabled = canRemove && count > 0;
				if (ModMenu.RoseBtn("-1", 28)) GameMethodResolver.SetItemCount(item, count - 1);
				GUI.enabled = canRemove;
				if (ModMenu.RoseBtn("+1", 28)) GameMethodResolver.SetItemCount(item, count + 1);
				if (ModMenu.RoseBtn("+10", 32)) GameMethodResolver.SetItemCount(item, count + 10);
				if (ModMenu.RoseBtn("+50", 34)) GameMethodResolver.SetItemCount(item, count + 50);
				if (ModMenu.GoldBtn("设 99", 46)) GameMethodResolver.SetItemCount(item, 99);
				GUILayout.EndHorizontal();
			}
			GUILayout.EndScrollView();

			GUILayout.BeginHorizontal();
			bool enabled = GUI.enabled;
			GUI.enabled = enabled && _page > 0;
			bool first = ModMenu.RoseBtn("首页", 48);
			bool previous = ModMenu.RoseBtn("上一页", 58);
			GUI.enabled = enabled;
			GUILayout.FlexibleSpace();
			ModMenu.Label($"{_page + 1} / {pageCount} 页 · {Matches.Count} 件");
			GUILayout.FlexibleSpace();
			GUI.enabled = enabled && _page + 1 < pageCount;
			bool next = ModMenu.RoseBtn("下一页", 58);
			bool last = ModMenu.RoseBtn("末页", 48);
			GUI.enabled = enabled;
			GUILayout.EndHorizontal();

			if (first) GoToPage(0);
			if (last) GoToPage(pageCount - 1);
			if (previous) GoToPage(_page - 1);
			if (next) GoToPage(_page + 1);
		}

	}
}
