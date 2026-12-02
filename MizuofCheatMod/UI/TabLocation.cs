using MizuofCheatMod.Utils;

namespace MizuofCheatMod.UI
{
	internal static class TabLocation
	{
		private static readonly (string Name, LocationType Destination)[] Destinations =
		{
			("回家", LocationType.HOME), ("中央广场", LocationType.CENTRAL),
			("学园", LocationType.ACADEMY), ("郊外", LocationType.SUBURB),
			("面包店", LocationType.CENTRAL_BAKERY), ("食堂", LocationType.CENTRAL_CAFETERIA),
			("武器店", LocationType.CENTRAL_WEAPONSHOP), ("服装店", LocationType.CENTRAL_DRESSSHOP)
		};

		internal static void Render()
		{
			ModMenu.Section("地点传送");
			ModMenu.Card(() =>
			{
				var data = GameReflect.MyData.Obj as MyData;
				ModMenu.Label(data == null ? "进入存档后可传送。" : $"当前位置 {data.location} · {data.situation}");
				ModMenu.Gap(8);
				foreach (var destination in Destinations)
				{
					if (ModMenu.RoseBtn(destination.Name, 140))
						GameActions.Schedule(() => GameActions.RunFieldAction((controller, current) =>
						{
							LocationType target = destination.Destination;
							if (current.periodDataCurrent.isChildhood)
							{
								if (target == LocationType.CENTRAL) target = LocationType.CHILDHOOD_CENTRAL;
								else if (target == LocationType.HOME) target = LocationType.CHILDHOOD_HOME;
								else return "幼年阶段可传送到家或中央广场。";
							}
							if (current.location == target) return $"已在{destination.Name}。";
							controller.ChangeLocation(target, 0f, false, true);
							Main.PanelVisible = false;
							return $"已请求前往{destination.Name}。";
						}));
				}
				ModMenu.Gap(8);
				ModMenu.Label(GameActions.Status);
			});
		}
	}
}
