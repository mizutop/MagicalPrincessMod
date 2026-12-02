using MelonLoader;
using MizuofCheatMod.Utils;
using UnityEngine;

namespace MizuofCheatMod.UI
{
	internal static class TabEvents
	{
		private static bool _confirmStoryExit;
		private static string _storyKeyInput;
		private static string _storyKeyStatus = string.Empty;
		private static string _eventIdBuf = string.Empty;
		private static string _achievementId = string.Empty;
		private static string _achievementStatus = string.Empty;
		private static Vector2 _endingScroll;
		private static int _selectedEndingJob = -1;

		internal static void Render()
		{
			ModMenu.Section("结局与事件");
			ModMenu.TwoCol(delegate
			{
				// === 结局触发 ===
				ModMenu.Card(delegate
				{
					ModMenu.BoldLabel("结局控制");
					ModMenu.Gap(2f);

					// 结局替换开关（最多替换6个）
					bool allJobs = FeatureRegistry.IsEnabled("ending_all_jobs");
					if (ModMenu.Toggle("替换结局选择面板", allJobs,
						"开启后游戏的结局选择界面只显示你选的 ≤6 个结局"))
					{
						bool newVal = !allJobs;
						FeatureRegistry.SetEnabled("ending_all_jobs", newVal);
						if (!newVal)
						{
							Harmony.PatchController.SetCustomJobIds(null);
						}
					}
					if (allJobs)
					{
						int count = Harmony.PatchController.GetCustomJobIds().Count;
						ModMenu.Label("已选 " + count + " / 6 个结局");
					}
					else
					{
						ModMenu.Label("关闭时使用游戏原本的结局判定");
					}
					ModMenu.Gap(2f);

					ModMenu.BoldLabel(allJobs ? "选择要替换的职业（最多 6 个）" : "选择要播放的职业结局");
					ModMenu.Gap(2f);
					var savedIds = new System.Collections.Generic.HashSet<int>(
						Harmony.PatchController.GetCustomJobIds());
					_endingScroll = GUILayout.BeginScrollView(_endingScroll, GUILayout.Height(200));
					Dyn endingJobs = GameReflect.MyData.O("endingJobDataList");
					if (endingJobs)
					{
						for (int i = 0; i < endingJobs.Count; i++)
						{
							string jName = endingJobs[i].S("name");
							int jId = endingJobs[i].I("jobId");
							bool isChecked = savedIds.Contains(jId);
							Color prev = GUI.backgroundColor;
							if (isChecked || (!allJobs && _selectedEndingJob == i))
							{
								GUI.backgroundColor = Color.green;
							}
							if (GUILayout.Button((isChecked ? "✓ " : "  ") + "[" + jId + "] " + jName,
								GUIStyleBuilder.PillBtn, GUILayout.Height(20)))
							{
								if (allJobs)
								{
									var current = Harmony.PatchController.GetCustomJobIds();
									if (current.Contains(jId))
									{
										current.Remove(jId);
									}
									else if (current.Count < 6)
									{
										current.Add(jId);
									}
									Harmony.PatchController.SetCustomJobIds(current);
								}
								else
								{
									_selectedEndingJob = i;
								}
							}
							GUI.backgroundColor = prev;
						}
					}
					else
					{
						ModMenu.Label("(无结局数据)");
					}
					GUILayout.EndScrollView();

					ModMenu.Gap(4f);

					// 触发 / 应用按钮
					bool eaJobs = FeatureRegistry.IsEnabled("ending_all_jobs");
					if (eaJobs)
					{
						int cnt = Harmony.PatchController.GetCustomJobIds().Count;
						if (cnt > 0)
						{
							ModMenu.Label("已选 " + cnt + " 个结局，进入游戏毕业流程即可看到替换效果");
						}
						else
						{
							ModMenu.Label("请勾选最多6个结局来替换游戏的选择面板");
						}
					}
					else if (_selectedEndingJob >= 0 && endingJobs && _selectedEndingJob < endingJobs.Count)
					{
						if (ModMenu.GoldBtn("播放所选职业结局", 180))
						{
							int jobId = endingJobs[_selectedEndingJob].I("jobId");
							GameActions.Schedule(() => GameActions.RunFieldAction(
								(controller, data) => EndingTriggerDiscovery.TriggerEnding(controller, data, jobId)));
						}
					}
					else
					{
						ModMenu.Label("从上方列表选择一个职业。");
					}
				});

				// === 快速进入毕业流程 ===
				ModMenu.Card(delegate
				{
					ModMenu.BoldLabel("快速触发结局");
					ModMenu.Gap(2f);
					ModMenu.Label("跳过年终回顾，直接打开游戏的职业选择。");
					ModMenu.Gap(4);
					if (ModMenu.CoralBtn("打开职业选择", 160))
					{
						GameActions.Schedule(() => GameActions.RunFieldAction(EndingTriggerDiscovery.QuickTriggerEnding));
					}
				});

				ModMenu.Card(TabAcademy.RenderSkills);
			}, delegate
			{
				ModMenu.Card(RenderStoryRecovery);
				ModMenu.Card(delegate
				{
					ModMenu.BoldLabel("按编号播放剧情");
					ModMenu.Label("使用游戏事件编号，例如 MAIN_17_1。");
					ModMenu.Gap(6);
					GUILayout.BeginHorizontal();
					_eventIdBuf = GUILayout.TextField(_eventIdBuf, GUIStyleBuilder.TextField,
						GUILayout.ExpandWidth(true), GUILayout.Height(22));
					if (ModMenu.RoseBtn("播放", 64))
					{
						string eventId = _eventIdBuf.Trim();
						GameActions.Schedule(() => GameActions.RunFieldAction(
							(controller, data) => GameActions.PlayStory(controller, data, eventId)));
					}
					GUILayout.EndHorizontal();
					ModMenu.Label(GameActions.Status);
				});

				// === 结局诊断 ===
				ModMenu.Card(delegate
				{
					ModMenu.BoldLabel("结局诊断工具");
					ModMenu.Gap(2f);
					if (ModMenu.GoldBtn("诊断结局API", 150))
					{
						EndingTriggerDiscovery.Discover();
						ModMenu.Label("诊断完成，请查看 MelonLoader 日志");
					}
					ModMenu.Label("扫描 MyData/GStatus/PeriodData 所有字段");
					ModMenu.Label("分析周期上限和剩余回合相关数据");
					ModMenu.Label("结果输出到日志窗口");
				});

				// === 成就操作快捷 ===
				ModMenu.Card(delegate
				{
					ModMenu.BoldLabel("成就快捷操作");
					ModMenu.Gap(2f);
					GUILayout.BeginHorizontal();
					ModMenu.Label("成就编号");
					_achievementId = GUILayout.TextField(_achievementId, GUIStyleBuilder.TextField,
						GUILayout.Width(80), GUILayout.Height(20));
					if (ModMenu.RoseBtn("解锁", 52))
					{
						Dyn achievements = GameReflect.GetSingleton("AchievementController");
						if (!int.TryParse(_achievementId.Trim(), out int id) || id < 0)
							_achievementStatus = "请输入数字成就编号。";
						else if (!achievements)
							_achievementStatus = "成就系统尚未加载。";
						else
						{
							achievements.CM("Unlock", id);
							_achievementStatus = $"已请求解锁成就 {id}。";
						}
					}
					GUILayout.EndHorizontal();
					ModMenu.Label(_achievementStatus);
					ModMenu.Gap(6);
					if (ModMenu.GoldBtn("解锁全部成就(0-103)", 180))
					{
						Dyn ac = GameReflect.GetSingleton("AchievementController");
						if (ac)
						{
							for (int i = 0; i <= 103; i++)
							{
								ac.CM("Unlock", i);
							}
							ModMenu.Label("已尝试解锁0-103");
						}
					}
					ModMenu.Gap(2f);
					if (ModMenu.CoralBtn("重置成就(清空已解锁)", 180))
					{
						Dyn m = GameReflect.MyData;
						if (m)
						{
							Dyn gs = m.O("gstatus");
							if (gs)
							{
								// 清空已解锁列表
								var unlockedList = gs.O("acvUnlockedIds");
								if (unlockedList != null && unlockedList.Obj is System.Collections.IList list)
								{
									list.Clear();
									ModMenu.Label("已清空");
								}
							}
						}
					}
				});
			});
		}

		private static void RenderStoryRecovery()
		{
			ModMenu.BoldLabel("剧情跳过与恢复");
			ModMenu.Gap(6);
			if (ModMenu.GoldBtn($"跳过当前剧情 ({ModConfig.StorySkipKey})", 175))
			{
				_confirmStoryExit = false;
				GameActions.Schedule(GameActions.SkipCurrentStory);
			}
			ModMenu.Gap(4);
			GUILayout.BeginHorizontal();
			if (ModMenu.CoralBtn(_confirmStoryExit ? "确认返回标题" : "卡住时返回标题", 150))
			{
				if (_confirmStoryExit) GameActions.Schedule(GameActions.ReturnToTitleWithoutSaving);
				_confirmStoryExit = !_confirmStoryExit;
			}
			bool enabled = GUI.enabled;
			GUI.enabled = enabled && _confirmStoryExit;
			if (ModMenu.RoseBtn("取消", 52)) _confirmStoryExit = false;
			GUI.enabled = enabled;
			GUILayout.EndHorizontal();
			ModMenu.Label(_confirmStoryExit ? "返回标题会丢弃未保存的进度。" : GameActions.Status);
			ModMenu.Gap(8);
			GUILayout.BeginHorizontal();
			ModMenu.Label("跳过快捷键");
			_storyKeyInput = GUILayout.TextField(_storyKeyInput ?? ModConfig.StorySkipKey.ToString(),
				GUIStyleBuilder.TextField, GUILayout.Width(58), GUILayout.Height(20));
			if (ModMenu.RoseBtn("保存", 48))
				_storyKeyStatus = ModConfig.TrySetStorySkipKey(_storyKeyInput)
					? $"已保存为 {ModConfig.StorySkipKey}。" : "请输入 F6–F15。";
			if (ModMenu.RoseBtn("恢复默认", 82))
			{
				_storyKeyInput = ModConfig.DefaultStorySkipKey.ToString();
				ModConfig.TrySetStorySkipKey(_storyKeyInput);
				_storyKeyStatus = $"已恢复 {ModConfig.DefaultStorySkipKey}。";
			}
			GUILayout.EndHorizontal();
			ModMenu.Label(_storyKeyStatus);
		}

	}
}