using System;
using MizuofCheatMod.Utils;
using UnityEngine;

namespace MizuofCheatMod.UI
{
	internal static class TabSocial
	{
		private static int? _selectedId;
		private static int? _requestedId;
		private static int _group;
		private static int _requestedGroup;
		private static string _query = string.Empty;
		private static string _search = string.Empty;
		private static string _status = string.Empty;
		private static Vector2 _scroll;
		private static object _saveList;
		private static bool _confirmAll;
		private static readonly string[] Groups = { "关系", "互动次数", "同行与状态" };
		private static readonly (string Label, string Field, int Min, int Max)[][] Fields =
		{
			new[] { ("熟悉度", "fMeet", 0, 100), ("好感度", "fFavarite", 0, 100), ("恋爱阶段", "fLoveEvents", 0, 5) },
			new[] { ("对话累计", "fConversation", 0, int.MaxValue), ("约会累计", "fDate", 0, int.MaxValue),
				("送礼累计", "fPresent", 0, int.MaxValue), ("本月见面", "fMeetMonth", 0, int.MaxValue),
				("本月对话", "fConversationMonth", 0, int.MaxValue), ("本月约会", "fDateMonth", 0, int.MaxValue),
				("本月送礼", "fPresentMonth", 0, int.MaxValue) },
			new[] { ("战斗经验", "btlExp", 0, int.MaxValue), ("住院剩余期", "fBeHospitalized", 0, int.MaxValue),
				("离开剩余期", "fLeaved", 0, int.MaxValue) }
		};
		private static readonly string[][] Buffers = { new string[3], new string[7], new string[3] };

		internal static void Render()
		{
			ModMenu.Section("好友编辑");
			MyData game = GameReflect.MyData.Obj as MyData;
			var friends = game?.friendDataList;
			if (!ReferenceEquals(_saveList, friends))
			{
				_saveList = friends;
				_selectedId = _requestedId = null;
				_confirmAll = false;
				_status = string.Empty;
				ResetInputs();
			}

			if (Event.current.type == EventType.Layout)
			{
				if (_selectedId != _requestedId)
				{
					_selectedId = _requestedId;
					_status = string.Empty;
					_confirmAll = false;
					ResetInputs();
				}
				_group = _requestedGroup;
				_query = _search.Trim();
			}

			ModMenu.TwoCol(() => ModMenu.Card(() =>
			{
				ModMenu.BoldLabel("角色名单");
				ModMenu.Gap(4);
				GUILayout.BeginHorizontal();
				string search = GUILayout.TextField(_search, GUIStyleBuilder.TextField,
					GUILayout.ExpandWidth(true), GUILayout.Height(22));
				if (ModMenu.RoseBtn("清空", 48)) search = string.Empty;
				GUILayout.EndHorizontal();
				if (search != _search) _scroll = Vector2.zero;
				_search = search;
				ModMenu.Label("按名称、角色代号或编号搜索");
				_scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(295));
				int count = 0;
				if (friends != null)
				{
					string term = _query;
					foreach (FriendData friend in friends)
					{
						if (friend?.data == null) continue;
						string name = NameOf(friend);
						if (name.IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0 &&
							friend.chara.ToString().IndexOf(term, StringComparison.OrdinalIgnoreCase) < 0 &&
							friend.friendId.ToString() != term) continue;
						count++;
						if (GUILayout.Button($"{friend.friendId:D2}  {name}",
							_selectedId == friend.friendId ? GUIStyleBuilder.TabActive : GUIStyleBuilder.TabNormal,
							GUILayout.Height(24), GUILayout.ExpandWidth(true)) && _selectedId != friend.friendId)
						{
							_requestedId = friend.friendId;
						}
					}
				}
				if (count == 0) ModMenu.Label(friends == null ? "进入存档后可编辑好友。" : "没有找到匹配的角色。");
				GUILayout.EndScrollView();
				ModMenu.Label($"显示 {count} / {friends?.Count ?? 0} 位");
			}), () =>
			{
				FriendData friend = friends?.Find(candidate => candidate != null && candidate.friendId == _selectedId);
				ModMenu.Card(() => RenderSelected(friend));
				ModMenu.Card(() =>
				{
					ModMenu.BoldLabel("全员快捷操作");
					bool enabled = GUI.enabled;
					GUI.enabled = enabled && friends != null && friends.Count > 0;
					GUILayout.BeginHorizontal();
					if (ModMenu.RoseBtn("认识全部好友", 128))
					{
						int added = 0;
						foreach (FriendData member in friends)
						{
							if (member?.data == null || member.category != CharaCategory.FRIEND ||
								member.data.fLoveEvents > 0) continue;
							member.data.fLoveEvents = 1;
							member.data.fMeet = Math.Max(1, member.data.fMeet);
							added++;
						}
						_confirmAll = false;
						_status = $"新增认识 {added} 位好友。重新打开游戏好友页即可查看。";
					}
					GUILayout.EndHorizontal();
					ModMenu.Gap(4);
					GUILayout.BeginHorizontal();
					if (ModMenu.GoldBtn(_confirmAll ? "确认全员关系拉满" : "全员关系拉满", 155))
					{
						if (_confirmAll)
						{
							int updated = 0;
							foreach (FriendData member in friends)
							{
								if (member?.data == null) continue;
								GameMethodResolver.SetFriendMax(Dyn.Of(member.data));
								updated++;
							}
							_status = $"已更新 {updated} 位角色的熟悉度、好感度和恋爱阶段。";
						}
						_confirmAll = !_confirmAll;
					}
					GUI.enabled = GUI.enabled && _confirmAll;
					if (ModMenu.RoseBtn("取消", 52)) _confirmAll = false;
					GUILayout.EndHorizontal();
					GUI.enabled = enabled;
					ModMenu.Label(_status);
				});
			}, 320, 540);
		}

		private static void RenderSelected(FriendData friend)
		{
			if (friend?.data == null)
			{
				ModMenu.BoldLabel("角色资料");
				ModMenu.Label("从左侧选择要编辑的角色。");
				return;
			}

			Dyn data = Dyn.Of(friend.data);
			ModMenu.BoldLabel(NameOf(friend));
			ModMenu.Label($"熟悉 {friend.data.fMeet}   好感 {friend.data.fFavarite}   恋爱阶段 {friend.data.fLoveEvents}");
			ModMenu.Gap(6);
			GUILayout.BeginHorizontal();
			if (ModMenu.GoldBtn("关系拉满", 90))
			{
				GameMethodResolver.SetFriendMax(data);
				_status = $"已将 {NameOf(friend)} 的关系数值设为 100 / 100 / 5。";
			}
			if (ModMenu.RoseBtn("清除住院与离开", 132))
			{
				friend.data.fBeHospitalized = 0;
				friend.data.fLeaved = 0;
				_status = $"已清除 {NameOf(friend)} 的住院与离开计数。";
			}
			GUILayout.EndHorizontal();
			ModMenu.Gap(8);
			_requestedGroup = GUILayout.SelectionGrid(_requestedGroup, Groups, 3, GUIStyleBuilder.GridButton, GUILayout.Height(25));
			ModMenu.Gap(6);
			for (int i = 0; i < Fields[_group].Length; i++)
			{
				var field = Fields[_group][i];
				ModMenu.SmartInputRow(field.Label, data, field.Field, ref Buffers[_group][i], value =>
				{
					int applied = Mathf.Clamp(value, field.Min, field.Max);
					GameMethodResolver.SetFriendField(data, field.Field, applied);
					_status = $"{field.Label}已设为 {applied}。";
				});
			}
			if (_group == 2) ModMenu.Label($"当前战斗等级 {friend.data.levelBattle}，游戏会按经验等数值重算。");
		}

		private static string NameOf(FriendData friend)
		{
			string translated = string.IsNullOrEmpty(friend.nameKey) ? null : LangData.GetWord(friend.nameKey);
			if (!string.IsNullOrEmpty(translated) && translated != friend.nameKey) return translated;
			return string.IsNullOrEmpty(friend.name) ? friend.chara.ToString() : friend.name;
		}

		private static void ResetInputs()
		{
			foreach (string[] group in Buffers) Array.Clear(group, 0, group.Length);
		}
	}
}
