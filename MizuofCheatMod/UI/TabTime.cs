using MizuofCheatMod.Utils;
using UnityEngine;

namespace MizuofCheatMod.UI
{
	internal static class TabTime
	{
		private static bool _frozen;

		internal static void Render()
		{
			ModMenu.Section("时间");
			ModMenu.TwoCol(delegate
			{
				ModMenu.Card(delegate
				{
					ModMenu.BoldLabel("当前时间");
					ModMenu.Gap(2f);
					Dyn m = GameReflect.MyData;
					if (m)
					{
						ModMenu.ValueLabel("第 " + m.I("period") + " 期");
						ModMenu.Label("时刻 " + m.S("situation"));
						Dyn pd = m.O("periodDataCurrent");
						if (pd)
						{
							ModMenu.Label("年份 " + pd.I("year") + "    月份 " + pd.I("month"));
						}
					}
					else
					{
						ModMenu.Label("等待游戏加载...");
					}
				});
				ModMenu.Card(delegate
				{
					ModMenu.BoldLabel("时刻切换");
					ModMenu.Gap(2f);
					GUILayout.BeginHorizontal();
					if (ModMenu.RoseBtn("白天", 70))
					{
						GameMethodResolver.SetSituation(1);
					}
					if (ModMenu.RoseBtn("夜晚", 70))
					{
						GameMethodResolver.SetSituation(2);
					}
					if (ModMenu.RoseBtn("红月", 70))
					{
						GameMethodResolver.SetSituation(3);
					}
					GUILayout.EndHorizontal();
					ModMenu.Label("修改situation值切换时刻");
				});
			}, delegate
			{
				ModMenu.Card(delegate
				{
					ModMenu.BoldLabel("功能开关");
					ModMenu.Gap(2f);
					if (ModMenu.Toggle("时间冻结", _frozen, "阻止时间自动推进"))
					{
						_frozen = !_frozen;
						FeatureRegistry.SetEnabled("time_freeze", _frozen);
					}
					ModMenu.Label("冻结后游戏内时间不会变化");
					ModMenu.Gap(4f);
					if (ModMenu.GoldBtn("推进到下一期", 150))
						GameActions.Schedule(() => GameActions.RunFieldAction(AdvanceMonth));
					ModMenu.Label(GameActions.Status);
				});
			});
		}

		private static string AdvanceMonth(GameController controller, MyData data)
		{
			if (FeatureRegistry.IsEnabled("time_freeze")) return "请先关闭时间冻结。";
			if (data.periodDataList == null || data.statusDataHistory == null || data.period < 0 ||
				data.period >= data.statusDataHistory.Count || data.period >= data.periodDataList.Count - 1)
				return "当前已到最后一期或缺少月结数据。";
			controller.CloseMonth();
			Main.PanelVisible = false;
			return "已请求执行本期月末剧情及结算。";
		}
	}
}
