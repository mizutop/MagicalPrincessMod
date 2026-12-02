using MizuofCheatMod.Utils;
using UnityEngine;

namespace MizuofCheatMod.UI
{
	internal static class TabCombat
	{
		// 战斗属性编辑缓冲区
		private static string _bufHP = string.Empty, _bufATK = string.Empty, _bufDEF = string.Empty;
		private static string _bufSPD = string.Empty, _bufBATK = string.Empty, _bufWATK = string.Empty;
		private static string _bufMDEF = string.Empty, _bufSTA = string.Empty, _bufMSTA = string.Empty;
		private static string _bufLUCK = string.Empty, _bufBMale = string.Empty, _bufBFemale = string.Empty;
		private static bool _statLock;

		internal static void Render()
		{
			ModMenu.Section("战斗");
			ModMenu.TwoCol(delegate
			{
				ModMenu.Card(delegate
				{
					bool inBattle = GameActions.Controller?.isBattleActive == true;
					ModMenu.BoldLabel(inBattle ? "战斗进行中" : "当前未进入战斗");
					ModMenu.Gap(8);
					GUILayout.BeginHorizontal();
					if (ModMenu.RoseBtn("白天训练战", 130))
						GameActions.Schedule(() => GameActions.RunFieldAction(GameActions.StartPracticeBattle));
					if (ModMenu.RoseBtn("本期红月战斗", 130))
						GameActions.Schedule(() => GameActions.RunFieldAction(GameActions.OpenRedMoonBattle));
					GUILayout.EndHorizontal();
					ModMenu.Gap(6);
					bool enabled = GUI.enabled;
					GUI.enabled = enabled && inBattle;
					if (ModMenu.GoldBtn("结算为胜利", 180))
						GameActions.Schedule(GameActions.WinBattle);
					GUI.enabled = enabled;
					ModMenu.Label("训练战由爱丽丝单人出战。战斗中按 F5 可结算胜利。");
					ModMenu.Label(GameActions.Status);
				});
				ModMenu.Card(delegate
				{
					ModMenu.BoldLabel("战斗模式");
					ModMenu.Gap(2f);
					bool god = FeatureRegistry.IsEnabled("combat_god");
					if (ModMenu.Toggle("无敌模式", god, "角色不会受到伤害"))
					{
						FeatureRegistry.SetEnabled("combat_god", !god);
					}

					ModMenu.Gap(4f);
					bool hk = FeatureRegistry.IsEnabled("combat_1hk");
					if (ModMenu.Toggle("一击必杀", hk, "攻击即秒杀敌人"))
					{
						FeatureRegistry.SetEnabled("combat_1hk", !hk);
					}

				});
				ModMenu.Card(delegate
				{
					ModMenu.BoldLabel("战斗属性锁定");
					ModMenu.Gap(2f);
					if (ModMenu.Toggle("战斗中锁定属性", _statLock, "战斗中每帧恢复bstatus"))
					{
						_statLock = !_statLock;
						FeatureRegistry.SetEnabled("combat_stat_lock", _statLock);
						if (_statLock)
						{
							Main.CacheCombatStats();
						}
					}
					ModMenu.Label("开启后战斗中每帧恢复bstatus值");
				});

			}, delegate
			{
				ModMenu.Card(delegate
				{
					ModMenu.BoldLabel("爱丽丝战斗力");
					ModMenu.Gap(2f);
					Dyn bs = GameReflect.MyData.O("bstatus");
					if (bs)
					{
						FloatRow("HP", bs, "hp", ref _bufHP);
						FloatRow("攻击力", bs, "atk", ref _bufATK);
						FloatRow("防御力", bs, "defence", ref _bufDEF);
						FloatRow("速度", bs, "speed", ref _bufSPD);
						FloatRow("体力", bs, "stamina", ref _bufSTA);
						FloatRow("黑魔法", bs, "batk", ref _bufBATK);
						FloatRow("白魔法", bs, "watk", ref _bufWATK);
						FloatRow("魔法抗性", bs, "mdefence", ref _bufMDEF);
						FloatRow("咏唱速度", bs, "mstamina", ref _bufMSTA);
						FloatRow("幸运", bs, "luck", ref _bufLUCK);
						FloatRow("男性增益", bs, "buffMale", ref _bufBMale);
						FloatRow("女性增益", bs, "buffFemale", ref _bufBFemale);
						ModMenu.Gap(2f);
						if (ModMenu.GoldBtn("战斗属性设为 99999", 180))
						{
							bs.SF("hp", 99999); bs.SF("atk", 99999); bs.SF("defence", 99999);
							bs.SF("speed", 99999); bs.SF("stamina", 99999); bs.SF("batk", 99999);
							bs.SF("watk", 99999); bs.SF("mdefence", 99999); bs.SF("mstamina", 99999);
							bs.SF("luck", 99999); bs.SF("buffMale", 99999); bs.SF("buffFemale", 99999);
							Main.CacheCombatStats();
							ModMenu.Label("已执行并缓存");
						}
					}
					else
					{
						ModMenu.Label("等待战斗数据加载...");
					}
				});
			});
		}

		/// <summary>
		/// 浮点数版输入行：读取用 F() 写入用 SF()，支持小数
		/// </summary>
		private static void FloatRow(string label, Dyn target, string field, ref string buf)
		{
			GUILayout.BeginHorizontal(GUILayout.Height(20));
			GUILayout.Label(label, GUIStyleBuilder.ToggleText, GUILayout.Width(60));
			if (target?.Obj != null)
			{
				float val = target.F(field);
				GUILayout.Label(val.ToString("F1"), GUIStyleBuilder.ValueText, GUILayout.Width(50));
			}
			buf = GUILayout.TextField(buf ?? string.Empty, GUIStyleBuilder.TextField,
				GUILayout.Width(60), GUILayout.Height(18));
			if (ModMenu.RoseBtn("Set", 36) && target?.Obj != null && float.TryParse(buf, out float parsed))
			{
				target.SF(field, parsed);
				Main.CacheCombatStats();
			}
			GUILayout.EndHorizontal();
		}
	}
}
