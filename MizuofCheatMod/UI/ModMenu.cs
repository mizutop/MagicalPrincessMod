using System;
using MelonLoader;
using UnityEngine;
using MizuofCheatMod.Utils;

namespace MizuofCheatMod.UI
{
	internal static class ModMenu
	{
		private const int PW = 920;
		private const int PH = 560;
		private const int TB = 38;
		private const int SB = 26;
		private const int CH = PH - TB - SB;
		internal const int ColW = 430;
		internal const int ColGap = 10;

		internal static int ActiveTab { get; private set; }
		private static Vector2 _scroll;
		private static int _pendingTab = -1;
		private static Rect _winRect;
		private static bool _renderFail;
		private static float _retryTime;

		private static readonly string[] TabNames = {
			"玩家", "物品", "时间", "战斗",
			"社交", "地点", "课程", "成就", "HOOK", "结局/事件"
		};

		internal static void SetActiveTab(int idx)
		{
			if (idx >= 0 && idx < TabNames.Length)
			{
				ActiveTab = idx;
				_scroll = Vector2.zero;
			}
		}

		private static GUIStyle _overlayStyle;
		private static GUIStyle _panelBgStyle;
		private static GUIStyle _panelBdrStyle;
		private static bool _stylesCached;

		private static void EnsureStyles()
		{
			if (_stylesCached)
			{
				return;
			}
			_stylesCached = true;
			_overlayStyle = BgStyle(new Color(0.19f, 0.12f, 0.15f, 0.48f));
			_panelBgStyle = BgStyle(GUIStyleBuilder.Palettes.BgPanel);
			_panelBdrStyle = BdrStyle();
		}

		internal static void RenderMainWindow()
		{
			if (_renderFail && Time.realtimeSinceStartup - _retryTime < 5f)
			{
				return;
			}
			Matrix4x4 previousMatrix = GUI.matrix;
			try
			{
				EnsureStyles();
				if (Event.current.type == EventType.Layout && _pendingTab >= 0)
				{
					SetActiveTab(_pendingTab);
					_pendingTab = -1;
				}
				float scale = Mathf.Clamp(Mathf.Min((Screen.width - 24f) / PW, (Screen.height - 24f) / PH), 0.1f, 1f);
				_winRect = new Rect((Screen.width / scale - PW) / 2f, (Screen.height / scale - PH) / 2f, PW, PH);

				Color prevBg = GUI.backgroundColor;
				Color prevContent = GUI.contentColor;

				GUI.Box(new Rect(0, 0, Screen.width, Screen.height), string.Empty, _overlayStyle);

				GUI.matrix = previousMatrix * Matrix4x4.Scale(new Vector3(scale, scale, 1f));
				GUI.BeginGroup(_winRect);
				GUI.Box(new Rect(0, 0, PW, PH), string.Empty, _panelBgStyle);
				GUI.Box(new Rect(0, 0, PW, PH), string.Empty, _panelBdrStyle);

				GUILayout.BeginArea(new Rect(0, 5, PW, TB - 5));
				RenderTabBar();
				GUILayout.EndArea();
				GUILayout.BeginArea(new Rect(0, TB, PW, CH));
				RenderContent();
				GUILayout.EndArea();
				GUILayout.BeginArea(new Rect(0, PH - SB, PW, SB));
				RenderStatusBar();
				GUILayout.EndArea();

				GUI.EndGroup();
				GUI.backgroundColor = prevBg;
				GUI.contentColor = prevContent;
			}
			catch (Exception ex)
			{
				MelonLogger.Msg("[ModMenu] " + ex.Message);
				_renderFail = true;
				_retryTime = Time.realtimeSinceStartup;
				RecoverLayout();
			}
			finally
			{
				GUI.matrix = previousMatrix;
			}
		}

		private static void RecoverLayout()
		{
			try
			{
				int max = 10;
				while (max-- > 0)
				{
					GUILayout.EndScrollView();
				}
			}
			catch
			{
			}
			try
			{
				int max = 10;
				while (max-- > 0)
				{
					GUILayout.EndVertical();
				}
			}
			catch
			{
			}
			try
			{
				int max = 10;
				while (max-- > 0)
				{
					GUILayout.EndHorizontal();
				}
			}
			catch
			{
			}
		}

		private static GUIStyle BgStyle(Color c)
		{
			GUIStyle s = new GUIStyle(GUI.skin.box)
			{
				normal = { background = GUIStyleBuilder.Solid(c) },
				border = new RectOffset(0, 0, 0, 0),
				padding = new RectOffset(0, 0, 0, 0),
				margin = new RectOffset(0, 0, 0, 0)
			};
			return s;
		}

		private static GUIStyle BdrStyle()
		{
			GUIStyle s = new GUIStyle(GUI.skin.box)
			{
				normal = { background = GUIStyleBuilder.Solid(GUIStyleBuilder.Palettes.BorderLight) },
				border = new RectOffset(1, 1, 1, 1),
				padding = new RectOffset(0, 0, 0, 0)
			};
			return s;
		}

		private static void RenderTabBar()
		{
			GUILayout.BeginHorizontal(GUILayout.Height(30));
			GUILayout.Space(8);
			for (int i = 0; i < TabNames.Length; i++)
			{
				bool active = i == ActiveTab;
				if (GUILayout.Button(TabNames[i],
					active ? GUIStyleBuilder.TabActive : GUIStyleBuilder.TabNormal,
					GUILayout.Height(28)))
				{
					_pendingTab = i;
				}
				GUILayout.Space(2);
			}
			GUILayout.FlexibleSpace();
			if (RoseBtn("关闭", 56)) Main.PanelVisible = false;
			GUILayout.Space(8);
			GUILayout.EndHorizontal();
		}

		private static void RenderContent()
		{
			GUILayout.BeginVertical(GUILayout.Height(CH));

			// 临时替换GUI.skin滚动条样式
			GUIStyle savedVScroll = GUI.skin.verticalScrollbar;
			GUIStyle savedVThumb = GUI.skin.verticalScrollbarThumb;
			GUIStyle savedHScroll = GUI.skin.horizontalScrollbar;
			GUIStyle savedHThumb = GUI.skin.horizontalScrollbarThumb;
			GUI.skin.verticalScrollbar = GUIStyleBuilder.Scrollbar;
			GUI.skin.verticalScrollbarThumb = GUIStyleBuilder.ScrollbarThumb;
			GUI.skin.horizontalScrollbar = GUIStyleBuilder.ScrollbarHorizontal;
			GUI.skin.horizontalScrollbarThumb = GUIStyleBuilder.ScrollbarHThumb;

			_scroll = GUILayout.BeginScrollView(_scroll, false, true,
				GUILayout.Width(PW), GUILayout.Height(CH));

			GUILayout.BeginHorizontal();
			GUILayout.Space(8);
			GUILayout.BeginVertical(GUILayout.Width(PW - 16));
			try
			{
				switch (ActiveTab)
				{
					case 0:
						TabPlayer.Render();
						break;
					case 1:
						TabItems.Render();
						break;
					case 2:
						TabTime.Render();
						break;
					case 3:
						TabCombat.Render();
						break;
					case 4:
						TabSocial.Render();
						break;
					case 5:
						TabLocation.Render();
						break;
					case 6:
						TabAcademy.Render();
						break;
					case 7:
						TabAchievement.Render();
						break;
					case 8:
						TabHook.Render();
						break;
					case 9:
						TabEvents.Render();
						break;
				}
			}
			catch (Exception ex)
			{
				GUILayout.Label("Error: " + ex.Message, GUIStyleBuilder.Label);
			}
			GUILayout.EndVertical();
			GUILayout.Space(8);
			GUILayout.EndHorizontal();

			GUILayout.EndScrollView();

			// 恢复原始滚动条样式
			GUI.skin.verticalScrollbar = savedVScroll;
			GUI.skin.verticalScrollbarThumb = savedVThumb;
			GUI.skin.horizontalScrollbar = savedHScroll;
			GUI.skin.horizontalScrollbarThumb = savedHThumb;

			GUILayout.EndVertical();
		}

		private static void RenderStatusBar()
		{
			GUILayout.BeginHorizontal(GUILayout.Height(SB));
			GUILayout.Space(8);
			GUILayout.Label("Mizuof", GUIStyleBuilder.BoldLabel);
			GUILayout.FlexibleSpace();
			if (RoseBtn("B站", 54)) Application.OpenURL("https://space.bilibili.com/516995192/dynamic");
			if (RoseBtn("www.mizu7.top", 116)) Application.OpenURL("http://www.mizu7.top/");
			GUILayout.Space(8);
			GUILayout.EndHorizontal();
		}

		// ===== 面板交互组件 (无分隔线版本) =====

		internal static void Section(string title)
		{
			Color prev = GUI.contentColor;
			GUI.contentColor = GUIStyleBuilder.Palettes.Rose;
			GUILayout.Label("  " + title, GUIStyleBuilder.SectionTitle);
			GUI.contentColor = prev;
			GUILayout.Space(4);
		}

		internal static void Card(Action content)
		{
			Color prev = GUI.backgroundColor;
			GUI.backgroundColor = GUIStyleBuilder.Palettes.BgCard;
			GUILayout.BeginVertical(GUIStyleBuilder.Card);
			content?.Invoke();
			GUILayout.EndVertical();
			GUILayout.Space(6);
			GUI.backgroundColor = prev;
		}

		internal static bool Toggle(string label, bool cur, string desc)
		{
			GUILayout.BeginHorizontal(GUILayout.Height(20));
			Color prevC = GUI.contentColor;
			Color prevB = GUI.backgroundColor;

			GUI.contentColor = cur ? GUIStyleBuilder.Palettes.StatusOn : GUIStyleBuilder.Palettes.StatusOff;
			GUILayout.Label(cur ? "[ON]" : "[OFF]", GUILayout.Width(40));
			GUI.contentColor = prevC;

			GUILayout.Label(label, GUIStyleBuilder.ToggleText, GUILayout.Width(160));

			GUI.backgroundColor = cur ? GUIStyleBuilder.Palettes.BtnMint : GUIStyleBuilder.Palettes.BtnDisabled;
			string txt = cur ? "关闭" : "开启";
			bool click = GUILayout.Button(txt, GUIStyleBuilder.PillBtn, GUILayout.Width(50), GUILayout.Height(18));
			GUI.backgroundColor = prevB;

			GUILayout.EndHorizontal();
			return click;
		}

		internal static bool PillBtn(string text, Color color, int width = -1)
		{
			Color prev = GUI.backgroundColor;
			GUI.backgroundColor = color;
			bool result = width > 0
				? GUILayout.Button(text, GUIStyleBuilder.PillBtn, GUILayout.Width(width), GUILayout.Height(20))
				: GUILayout.Button(text, GUIStyleBuilder.PillBtn, GUILayout.Height(20));
			GUI.backgroundColor = prev;
			return result;
		}

		internal static bool RoseBtn(string text, int width = -1)
		{
			return PillBtn(text, GUIStyleBuilder.Palettes.BtnRose, width);
		}

		internal static bool GoldBtn(string text, int width = -1)
		{
			return PillBtn(text, GUIStyleBuilder.Palettes.BtnGold, width);
		}

		internal static bool CoralBtn(string text, int width = -1)
		{
			return PillBtn(text, GUIStyleBuilder.Palettes.BtnCoral, width);
		}

		internal static bool MintBtn(string text, int width = -1)
		{
			return PillBtn(text, GUIStyleBuilder.Palettes.BtnMint, width);
		}

		internal static void InputRow(string label, Dyn target, string field, ref string buf)
		{
			GUILayout.BeginHorizontal(GUILayout.Height(20));
			GUILayout.Label(label, GUIStyleBuilder.ToggleText, GUILayout.Width(100));
			if (target?.Obj != null)
			{
				int val = target.I(field);
				GUILayout.Label(val.ToString(), GUIStyleBuilder.ValueText, GUILayout.Width(50));
			}
			buf = GUILayout.TextField(buf ?? string.Empty, GUIStyleBuilder.TextField,
				GUILayout.Width(70), GUILayout.Height(18));
			if (RoseBtn("Set", 44) && target?.Obj != null && int.TryParse(buf, out int parsed))
			{
				target.SI(field, parsed);
			}
			GUILayout.EndHorizontal();
		}

		/// <summary>
		/// 使用 GameMethodResolver 优先调用游戏方法的输入行
		/// </summary>
		internal static void SmartInputRow(string label, Dyn target, string field, ref string buf, Action<int> resolverSet)
		{
			GUILayout.BeginHorizontal(GUILayout.Height(20));
			GUILayout.Label(label, GUIStyleBuilder.ToggleText, GUILayout.Width(100));
			if (target?.Obj != null)
			{
				int val = target.I(field);
				GUILayout.Label(val.ToString(), GUIStyleBuilder.ValueText, GUILayout.Width(50));
			}
			buf = GUILayout.TextField(buf ?? string.Empty, GUIStyleBuilder.TextField,
				GUILayout.Width(70), GUILayout.Height(18));
			if (RoseBtn("Set", 44) && target?.Obj != null && int.TryParse(buf, out int parsed))
			{
				resolverSet?.Invoke(parsed);
			}
			GUILayout.EndHorizontal();
		}

		internal static void InputRowEnum(string label, Dyn target, string field, ref string buf)
		{
			GUILayout.BeginHorizontal(GUILayout.Height(20));
			GUILayout.Label(label, GUIStyleBuilder.ToggleText, GUILayout.Width(100));
			if (target?.Obj != null)
			{
				int val = target.EInt(field);
				GUILayout.Label(val.ToString(), GUIStyleBuilder.ValueText, GUILayout.Width(50));
			}
			buf = GUILayout.TextField(buf ?? string.Empty, GUIStyleBuilder.TextField,
				GUILayout.Width(70), GUILayout.Height(18));
			if (RoseBtn("Set", 44) && target?.Obj != null && int.TryParse(buf, out int parsed))
			{
				target.SI(field, parsed);
			}
			GUILayout.EndHorizontal();
		}

		internal static void Label(string text)
		{
			GUILayout.Label(text, GUIStyleBuilder.Label);
		}

		internal static void BoldLabel(string text)
		{
			GUILayout.Label(text, GUIStyleBuilder.BoldLabel);
		}

		internal static void ValueLabel(string text)
		{
			GUILayout.Label(text, GUIStyleBuilder.ValueText);
		}

		internal static void Col(Action content, int width = ColW)
		{
			GUILayout.BeginVertical(GUILayout.Width(width));
			content?.Invoke();
			GUILayout.EndVertical();
		}

		internal static void TwoCol(Action left, Action right, int leftWidth = ColW, int rightWidth = ColW)
		{
			GUILayout.BeginHorizontal();
			Col(left, leftWidth);
			GUILayout.Space(ColGap);
			Col(right, rightWidth);
			GUILayout.EndHorizontal();
		}

		internal static void Gap(float px = 4f)
		{
			GUILayout.Space(px);
		}
	}
}
