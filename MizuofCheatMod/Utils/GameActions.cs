using System;
using System.Reflection;
using System.Collections.Generic;
using MelonLoader;

namespace MizuofCheatMod.Utils
{
	internal static class GameActions
	{
		private static readonly FieldInfo QueuePlaying = typeof(GameController).GetField(
			"isQueuePlaying", BindingFlags.Instance | BindingFlags.NonPublic);
		private static readonly FieldInfo SkipButton = typeof(MessageWindow).GetField(
			"buttonSkip", BindingFlags.Instance | BindingFlags.NonPublic);
		private static readonly FieldInfo IsSkipping = typeof(MessageWindow).GetField(
			"isSkipping", BindingFlags.Instance | BindingFlags.NonPublic);
		private static Func<string> _pending;
		private static BattleController _finishingBattle;
		internal static string Status { get; private set; } = string.Empty;

		internal static GameController Controller =>
			GameReflect.GetSingleton("GameController")?.Obj as GameController;

		internal static void Schedule(Func<string> action)
		{
			if (_pending != null) return;
			_pending = action;
			Status = "等待游戏执行…";
		}

		internal static void ExecutePending()
		{
			if (_finishingBattle != null && Controller?.isBattleActive != true)
				_finishingBattle = null;

			Func<string> action = _pending;
			if (action == null) return;
			_pending = null;
			try
			{
				Status = action();
				MelonLogger.Msg("[游戏操作] " + Status);
			}
			catch (Exception ex)
			{
				Status = "操作失败，详情见运行日志。";
				MelonLogger.Error("[游戏操作] " + ex.GetBaseException());
			}
		}

		internal static string RunFieldAction(Func<GameController, MyData, string> action)
		{
			GameController controller = Controller;
			MyData data = GameReflect.MyData.Obj as MyData;
			if (controller == null || !controller.isInited || data == null || !data.isInited ||
				data.periodDataCurrent == null)
				return "请先进入存档。";
			if (controller.isBattleActive) return "当前已有一场战斗，请先结算。";
			if (controller.GetEventQueueCount() != 0 || Equals(QueuePlaying?.GetValue(controller), true))
				return "游戏正在播放剧情或过场。先关闭面板，推进游戏对话后再试。";

			return action(controller, data);
		}

		internal static string SkipCurrentStory()
		{
			GameController controller = Controller;
			if (controller == null || !controller.isInited || controller.isBattleActive)
				return "请在非战斗的剧情页面使用跳过。";
			MessageWindow message = controller.messageWindow;
			if (message == null || !message.IsActive())
				return "没有可跳过的活动对话。如果画面卡住，可不保存返回标题。";
			if (SkipButton?.GetValue(message) is not ButtonBase button || button == null || IsSkipping == null)
				return "此版本未找到剧情跳过控件。";

			bool wasEnabled = button.actived;
			try
			{
				button.actived = true;
				if (!Equals(IsSkipping.GetValue(message), true)) message.SetSkipMode();
				if (!Equals(IsSkipping.GetValue(message), true))
					return "游戏未进入跳过状态，可尝试不保存返回标题。";
			}
			finally
			{
				button.actived = wasEnabled;
			}
			Main.PanelVisible = false;
			return "已启动游戏的剧情跳过。遇到选项时请在游戏里选择。";
		}

		internal static string ReturnToTitleWithoutSaving()
		{
			GameController controller = Controller;
			if (controller == null || !controller.isInited)
				return "当前没有可退出的游戏场景。";
			UnityEngine.Time.timeScale = 1f;
			controller.ToBackTitle(false, false);
			Main.PanelVisible = false;
			return "已请求不保存返回标题。";
		}

		internal static string OpenRedMoonBattle(GameController controller, MyData data)
		{
			if (data.situation != SituationType.RED_MOON)
				return "红月发生时才可进入这场战斗。";
			if (data.location == LocationType.REDMOON_BATTLE)
				return "已在红月战斗地点，请继续游戏内的出战流程。";
			if (data.status.isFinishRedMoonBattle)
				return "本期红月战斗已经结算。";
			controller.GoOutToBattle();
			Main.PanelVisible = false;
			return "已请求进入本期红月战斗。";
		}

		internal static string StartPracticeBattle(GameController controller, MyData data)
		{
			if (data.situation != SituationType.DAY)
				return "训练战仅在白天开放。红月时请使用本期红月战斗入口。";
			for (int wave = 1; wave <= 3; wave++)
			{
				if (data.GetBattleWaveData($"DAYBATTLE_1_{wave}") == null)
					return "当前存档未载入训练战数据。";
			}

			data.SetBattleFriends(new List<CharaType> { CharaType.ALICE });
			data.BuildDayBattleEnemyWaveDatas(1);
			controller.HideUI();
			controller.StartBattle(_ => controller.ShowUI());
			Main.PanelVisible = false;
			return "已请求进入森林训练战，结算后返回当前地点。";
		}

		internal static string WinBattle()
		{
			GameController controller = Controller;
			if (controller == null || !controller.isBattleActive)
				return "进入战斗后才可结算胜利。";

			BattleController battle = GameReflect.GetSingleton("BattleController")?.Obj as BattleController;
			if (battle == null || !battle.isInited || !battle.isIncludePlaying)
				return "战斗正在加载，请稍后再试。";
			if (_finishingBattle == battle)
				return "已请求胜利结算，请继续游戏。";

			battle.ToBattleFinishReady(true);
			_finishingBattle = battle;
			Main.PanelVisible = false;
			return "已请求胜利结算，请继续游戏查看结果。";
		}

		internal static string PlayStory(GameController controller, MyData data, string eventId)
		{
			if (string.IsNullOrWhiteSpace(eventId))
				return "请输入游戏剧情编号。";
			SerifConditionData story = data.SearchSequenceList(eventId, _addFlag: false);
			if (story == null)
				return $"剧情 {eventId} 当前不可用。请核对编号及存档的触发条件。";

			story = data.SearchSequenceList(eventId);
			if (story == null) return $"剧情 {eventId} 当前不可用。";
			controller.AddMessageQue(story);
			controller.ProcessEventQueue();
			Main.PanelVisible = false;
			return $"剧情 {eventId} 已进入播放队列。";
		}
	}
}
