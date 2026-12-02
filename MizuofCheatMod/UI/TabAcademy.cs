using MizuofCheatMod.Utils;
using UnityEngine;

namespace MizuofCheatMod.UI
{
	internal static class TabAcademy
	{
		private static string _buf = string.Empty;
		private static Vector2 _curScroll;
		private static string _result = string.Empty;

		internal static void Render()
		{
			ModMenu.Section("课程与技能");
			ModMenu.TwoCol(delegate
			{
				ModMenu.Card(delegate
				{
					ModMenu.BoldLabel("课程状态");
					ModMenu.Gap(2f);
					Dyn m = GameReflect.MyData;
					if (m)
					{
						ModMenu.Label("当前班级 " + m.S("acClass"));
						ModMenu.Label("课程次数 " + GameReflect.Status.I("curriculumSessions"));
						ModMenu.Gap(2f);
						if (ModMenu.GoldBtn("全部课程完成", 140))
						{
							Dyn curricula = m.O("curriculumDataList");
							if (curricula)
							{
								int completed = 0;
								for (int i = 0; i < curricula.Count; i++)
								{
									if (GameMethodResolver.CompleteCurriculum(curricula[i])) completed++;
								}
								_result = $"已标记 {completed} 门课程为完成。";
							}
						}
					}
					else
					{
						ModMenu.Label("等待游戏加载...");
					}
				});
				ModMenu.Card(delegate
				{
					ModMenu.BoldLabel("课程列表");
					ModMenu.Label(_result);
					ModMenu.Gap(2f);
					_curScroll = GUILayout.BeginScrollView(_curScroll, GUILayout.Height(200));
					Dyn m2 = GameReflect.MyData;
					if (m2)
					{
						Dyn curricula = m2.O("curriculumDataList");
						if (curricula)
						{
							for (int i = 0; i < curricula.Count; i++)
							{
								string cName = curricula[i].S("name");
								int cLv = curricula[i].I("level");
								string status = curricula[i].O("data").I("isComplete") > 0 ? "完成" : curricula[i].O("data").I("isActive") > 0 ? "进行中" : "未开放";
								GUILayout.BeginHorizontal();
								ModMenu.Label(cName + " Lv." + cLv + " [" + status + "]");
								GUILayout.FlexibleSpace();
								if (ModMenu.RoseBtn("完成", 52) && GameMethodResolver.CompleteCurriculum(curricula[i]))
									_result = $"已标记「{cName}」为完成。";
								GUILayout.EndHorizontal();
							}
						}
						else
						{
							ModMenu.Label("(无课程数据)");
						}
					}
					GUILayout.EndScrollView();
				});
				ModMenu.Card(RenderSkills);
			}, delegate
			{
				ModMenu.Card(delegate
				{
					ModMenu.BoldLabel("属性提升");
					ModMenu.Gap(2f);
					RenderAttributeBoost();
				});
				ModMenu.Card(delegate
				{
					ModMenu.BoldLabel("每轮可选课程（1–8）");
					ModMenu.Gap(2f);
					ModMenu.SmartInputRow("设定次数", GameReflect.Status, "curriculumSessions", ref _buf, v => GameMethodResolver.SetCurriculumSessions(v));
				});
			});
		}

		internal static void RenderSkills()
		{
			ModMenu.BoldLabel("普通技能与 EX 技能");
			var game = GameReflect.MyData.Obj as MyData;
			if (game == null || game.status == null || game.skillDataList == null)
			{
				ModMenu.Label("进入存档后可修改技能。");
				return;
			}

			ModMenu.Label($"技能点数 {game.status.skillPoint}");
			GUILayout.BeginHorizontal();
			if (ModMenu.GoldBtn("学习全部技能", 128))
				GameActions.Schedule(() =>
				{
					var data = GameReflect.MyData.Obj as MyData;
					if (data == null || !data.isInited || data.status == null || data.skillDataList == null)
						return "请先进入存档。";
					data.status.isUnlockSkillPhysical = true;
					data.status.isUnlockSkillIntelligence = true;
					data.status.isUnlockSkillCharm = true;
					data.status.isUnlockSkillSense = true;
					int learned = 0;
					foreach (SkillData skill in data.skillDataList)
					{
						if (skill?.data == null || skill.skillId == 0) continue;
						skill.data.isOpened = true;
						if (skill.data.isLearned) continue;
						int points = data.status.skillPoint;
						data.status.skillPoint = 1;
						try
						{
							if (data.LearnSkillFromSkillId(skill.skillId)) learned++;
						}
						finally
						{
							data.status.skillPoint = (int)System.Math.Min(int.MaxValue, (long)points + data.status.skillPoint);
						}
					}
					return $"新增学习 {learned} 项技能。";
				});
			if (ModMenu.RoseBtn("技能点 +999", 115))
				game.status.skillPoint = (int)System.Math.Min(int.MaxValue, (long)game.status.skillPoint + 999);
			GUILayout.EndHorizontal();
			ModMenu.Label(GameActions.Status);
		}

		private static readonly string[] Attributes =
		{
			"phyKinryoku", "phySeimei", "phyKonjyo", "phyBinsho",
			"intBungaku", "intSanjyutsu", "intMajyutsu", "intShinkou",
			"chaBibou", "chaShakou", "chaReigi", "chaDoutoku",
			"senSouzou", "senSousaku", "senOnkan", "senBikan"
		};

		internal static void RenderAttributeBoost()
		{
			Dyn status = GameReflect.Status;
			bool enabled = GUI.enabled;
			GUI.enabled = enabled && status;
			GUILayout.BeginHorizontal();
			if (ModMenu.GoldBtn("全属性 +10", 94)) Boost(status, 10);
			if (ModMenu.GoldBtn("全属性 +50", 94)) Boost(status, 50);
			if (ModMenu.GoldBtn("全属性 +100", 100)) Boost(status, 100);
			GUILayout.EndHorizontal();
			GUI.enabled = enabled;
		}

		private static void Boost(Dyn status, int amount)
		{
			foreach (string field in Attributes)
				GameMethodResolver.SetAttribute(field, (int)System.Math.Min(int.MaxValue, (long)status.I(field) + amount));
		}

	}
}
