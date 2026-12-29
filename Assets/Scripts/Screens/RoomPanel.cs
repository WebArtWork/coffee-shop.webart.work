using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WebArtWork.CoffeeShop
{
	/// <summary>Interiors from VRoom: open one by its project id or link, see what it gives, buy it, and load it again after a change.</summary>
	public sealed class RoomPanel
	{
		const int Shown = 2;

		readonly UiKit _kit;
		readonly CoffeeShopGame _game;
		string _typed = "";

		Business Business => _game.Business;

		public RoomPanel(UiKit kit, CoffeeShopGame game)
		{
			_kit = kit;
			_game = game;
		}

		public Action Fill(RectTransform panel, float x, float y, float width)
		{
			var live = new List<Action>();
			var line = y;

			// VRoom is where interiors of the game come from. Others may follow, each with its own card.
			var head = _kit.Card("VRoom", panel, x, line, width, 94, Palette.Ink);
			_kit.Picture(head, "Logo", "vroom", 12, 9, 76);
			_kit.Text(head, "VRoom", 104, 6, 200, 42, 32, Palette.Cream, TextAnchor.MiddleLeft, true, false);
			_kit.Text(head, "Draw your coffee shop in 3D, paste its link here, look at it and order the workers.", 104, 44, width - 124, 46, 19, Palette.Oat, TextAnchor.UpperLeft);
			line += 102;

			_kit.Card("Field", panel, x - 3, line - 3, width - 262, 64, Palette.Oat, 0.7f);
			var field = _kit.Input(panel, "Room id", "Paste the link or the id of a VRoom project", _typed, x, line, width - 268, 58, 21, text => _typed = text);
			var paste = _kit.Button(panel, "Paste", x + width - 260, line, 126, 58, UiKit.Look.Quiet, () => field.text = GUIUtility.systemCopyBuffer.Trim(), 20);
			paste.name = "Paste room";
			var open = _kit.Button(panel, "Open", x + width - 126, line, 126, 58, UiKit.Look.Primary, () => _game.Rooms.Load(_typed, true), 20);
			open.name = "Open room";
			live.Add(() => UiKit.SetState(open, _game.Rooms.Loading == null && _typed.Trim().Length > 0, UiKit.Look.Primary, "Open"));
			line += 62;

			var state = _kit.Text(panel, "", x, line, width, 28, 19, Palette.Muted);
			live.Add(() =>
			{
				var problem = _game.Rooms.Problem;
				var text = _game.Rooms.Loading != null ? "Loading the room and its furniture..." : problem ?? "";
				state.text = Say.It(text);
				state.color = _game.Rooms.Loading == null && problem != null ? Palette.Danger : Palette.Muted;
			});
			line += 32;

			// The VRoom team still draws them: until then the buttons only tell what comes.
			var templates = RoomLibrary.Templates;
			var part = (width - 8f * (templates.Length - 1)) / templates.Length;
			for (var i = 0; i < templates.Length; i++)
			{
				var template = templates[i];
				var ready = template.Project.Length > 0;
				var button = _kit.Button(panel, "", x + i * (part + 8f), line, part, 54, UiKit.Look.Accent, () => _game.Rooms.Load(template.Project, false, true), 19);
				button.name = "Room " + template.Name;
				UiKit.SetState(button, ready, ready ? UiKit.Look.Accent : UiKit.Look.Quiet, ready ? template.Name : Say.It("{0}: soon", Say.It(template.Name)));
			}
			line += 62;

			_kit.Text(panel, "Your rooms", x, line, width, 30, 22, Palette.Brand, TextAnchor.MiddleLeft, true, false);
			line += 34;
			var rooms = new List<RoomInterior>(Business.State.Rooms);
			rooms.Reverse();
			// The one in use first, then the newest.
			rooms.Sort((a, b) => (b.Id == Business.State.InteriorId).CompareTo(a.Id == Business.State.InteriorId));
			if (rooms.Count == 0) _kit.Text(panel, "No rooms yet. Open a project to see what it costs and how many guests fit in.", x, line, width, 60, 20, Palette.Muted, TextAnchor.UpperLeft);
			if (rooms.Count == 0) _kit.Text(panel, "Without a project: three ready rooms are in the tab Interior.", x, line + 66, width, 32, 20, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			for (var i = 0; i < rooms.Count && i < Shown; i++)
			{
				Card(panel, rooms[i], x, line, width, live);
				line += 148;
			}
			return () => { foreach (var action in live) action(); };
		}

		void Card(RectTransform panel, RoomInterior room, float x, float y, float width, List<Action> live)
		{
			var card = _kit.Card("Interior " + room.Id, panel, x, y, width, 138, Palette.Oat);
			var text = width - 226;
			// The name is written by a person: never translated.
			_kit.Text(card, room.Name, 20, 10, text, 38, 26, Palette.Ink, TextAnchor.MiddleLeft, true, false);
			var appeal = Math.Round((room.Appeal - 1) * 100);
			_kit.Text(card, appeal > 0 ? Say.It("{0} seats, {1}% more guests", room.Seats, appeal) : appeal < 0 ? Say.It("{0} seats, {1}% fewer guests", room.Seats, -appeal) : Say.It("{0} seats", room.Seats), 20, 48, text, 30, 21, Palette.Good, TextAnchor.MiddleLeft, true, false);
			var (note, bad) = Note(room);
			_kit.Text(card, note, 20, 80, text, 52, 19, bad ? Palette.Danger : Palette.Muted, TextAnchor.UpperLeft);

			live.Add(Panels.LookAt(_kit, _game, card, room, width - 194, 6, 176));
			var again = _kit.Button(card, "Update", width - 194, 96, 176, 36, UiKit.Look.Quiet, () => _game.Rooms.Load(RoomInterior.ProjectOf(room.Id), true), 20);
			again.name = "Update " + room.Id;
			live.Add(() => UiKit.SetState(again, _game.Rooms.Loading == null && _game.Business.State.Works == null, UiKit.Look.Quiet, "Update"));
		}

		public static (string Text, bool Bad) Note(RoomInterior room)
		{
			if (!room.HasTill && !room.HasMachine) return ("No till and no coffee machine: this shop will earn nothing.", true);
			if (!room.HasTill) return ("No till that guests can come to: this shop will earn nothing.", true);
			if (!room.HasMachine) return ("No coffee machine that a barista can use: this shop will earn nothing.", true);
			return room.Seats == 0 ? ("Nobody can sit here: coffee to go only.", true) : ("Everything that a coffee shop needs is here.", false);
		}
	}
}
