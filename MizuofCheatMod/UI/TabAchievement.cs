using MizuofCheatMod.Utils;
using UnityEngine;

namespace MizuofCheatMod.UI
{
	internal static class TabAchievement
	{
		private static string _idBuf = string.Empty;
		private static Vector2 _achScroll;

		private static Dyn AchievementController
		{
			get
			{
				return GameReflect.GetSingleton("AchievementController");
			}
		}

		private static string _status = string.Empty;

		internal static void Render()
		{
			ModMenu.Section("成就");
			var data = GameReflect.MyData.Obj as MyData;
			var entries = data?.achievementDataList;
			var unlocked = data?.gstatus?.acvUnlockedIds;
			if (entries == null || unlocked == null)
			{
				ModMenu.Label("进入存档后可查看游戏内成就。");
				return;
			}

			ModMenu.TwoCol(() => ModMenu.Card(() =>
			{
				int count = entries.FindAll(entry => entry != null && unlocked.Contains(entry.achievementId)).Count;
				ModMenu.BoldLabel($"已解锁 {count} / {entries.Count} 项");
				ModMenu.Label($"功绩点数 {data.gstatus.acvPoint}");
				_achScroll = GUILayout.BeginScrollView(_achScroll, GUILayout.Height(340));
				foreach (AchievementData entry in entries)
				{
					if (entry == null) continue;
					bool done = unlocked.Contains(entry.achievementId);
					string name = !done && entry.secretFlag != 0 ? "隐藏成就" : entry.name;
					ModMenu.Label($"{entry.achievementId:D3}  {name}  ·  {(done ? "已解锁" : "未解锁")}");
				}
				GUILayout.EndScrollView();
			}), () => ModMenu.Card(() =>
			{
				ModMenu.BoldLabel("按编号解锁成就");
				GUILayout.BeginHorizontal();
				_idBuf = GUILayout.TextField(_idBuf, GUIStyleBuilder.TextField,
					GUILayout.Width(75), GUILayout.Height(20));
				if (ModMenu.GoldBtn("解锁", 66))
				{
					if (!int.TryParse(_idBuf, out int id) || !entries.Exists(entry => entry?.achievementId == id))
						_status = "请输入列表中的成就编号。";
					else if (unlocked.Contains(id))
						_status = $"成就 {id} 已解锁。";
					else if (AchievementController?.Obj is global::AchievementController controller && controller != null)
						_status = controller.Unlock(id) ? $"成就 {id} 已解锁。" : $"成就 {id} 未解锁。";
					else
						_status = "成就系统尚未加载。";
				}
				GUILayout.EndHorizontal();
				if (ModMenu.CoralBtn("解锁全部成就", 150) &&
					AchievementController?.Obj is global::AchievementController batchController && batchController != null)
				{
					int added = 0;
					foreach (AchievementData entry in entries)
					{
						if (entry != null && !unlocked.Contains(entry.achievementId) &&
							batchController.Unlock(entry.achievementId)) added++;
					}
					_status = $"新增解锁 {added} 项成就。";
				}
				ModMenu.Label(_status);
			}), 520, 340);
		}
	}
}
