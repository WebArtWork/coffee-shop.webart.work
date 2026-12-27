using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ITKamianets.Engine.Journal.UI
{
	/// <summary>How the game draws cards, texts and buttons. Places are in units from the top left corner of the parent.</summary>
	public interface IJournalSkin
	{
		RectTransform Card(string name, Transform parent, float x, float y, float width, float height, Color colour, float corner);
		Text Text(Transform parent, string text, float x, float y, float width, float height, int size, Color colour, TextAnchor anchor, bool bold, bool wrap);
		Button Button(Transform parent, string name, string text, float x, float y, float width, float height, bool primary, int size, Action onClick);
	}

	public struct JournalColours
	{
		public Color Card, Ink, Muted, Good, Bad;
	}

	/// <summary>Everything in the list, already in the player's language and newest first.</summary>
	public sealed class JournalContent
	{
		public string OnlyFailures, Everything, Empty;
		/// <summary>One line above the list; null for none.</summary>
		public string Note;
		public List<JournalRow> Rows = new List<JournalRow>();
	}

	public sealed class JournalRow
	{
		public long Id;
		public bool Negative;
		public string Title, About, When, Money;
		/// <summary>Null when there is nothing to press.</summary>
		public string Action;
		/// <summary>Written instead of the button.</summary>
		public string Done;
	}

	/// <summary>A list of activities: failures are red and can be shown alone, and a row may have one button.</summary>
	public sealed class JournalView
	{
		const float Tabs = 48f;
		const float Note = 60f;
		const float Row = 92f;
		const float Gap = 8f;

		readonly IJournalSkin _skin;
		readonly JournalColours _colours;
		RectTransform _root;
		JournalContent _content;
		float _width, _height;
		float _scrolled = 1f;

		/// <summary>The player pressed the button of an activity.</summary>
		public Action<long> Pressed;

		public bool OnlyFailures { get; private set; } = true;

		public JournalView(IJournalSkin skin, JournalColours colours)
		{
			_skin = skin;
			_colours = colours;
		}

		public void Draw(RectTransform parent, float x, float y, float width, float height, JournalContent content)
		{
			_content = content;
			_width = width;
			_height = height;
			_root = _skin.Card("Journal", parent, x, y, width, height, Color.clear, 1f);
			Fill();
		}

		void Show(bool onlyFailures)
		{
			OnlyFailures = onlyFailures;
			_scrolled = 1f;
			for (var i = _root.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(_root.GetChild(i).gameObject);
			Fill();
		}

		void Fill()
		{
			var half = (_width - Gap) / 2f;
			_skin.Button(_root, "Journal failures", _content.OnlyFailures, 0, 0, half, Tabs, OnlyFailures, 22, () => Show(true));
			_skin.Button(_root, "Journal everything", _content.Everything, half + Gap, 0, half, Tabs, !OnlyFailures, 22, () => Show(false));
			var top = Tabs + 10f;
			if (_content.Note != null)
			{
				_skin.Text(_root, _content.Note, 4, top, _width - 8, Note, 21, _colours.Bad, TextAnchor.MiddleLeft, true, true);
				top += Note + 6f;
			}
			var rows = OnlyFailures ? _content.Rows.FindAll(r => r.Negative) : _content.Rows;
			if (rows.Count == 0)
			{
				_skin.Text(_root, _content.Empty, 60, top + 60, _width - 120, 140, 26, _colours.Muted, TextAnchor.MiddleCenter, false, true);
				return;
			}
			var list = Scroll(top, rows.Count * (Row + Gap) - Gap);
			for (var i = 0; i < rows.Count; i++) Draw(list, rows[i], i * (Row + Gap));
		}

		void Draw(RectTransform list, JournalRow row, float y)
		{
			var width = _width - 14f;
			var box = _skin.Card("Activity " + row.Id, list, 0, y, width, Row, _colours.Card, 1f);
			_skin.Card("Mark", box, 0, 14, 7, Row - 28, row.Negative ? _colours.Bad : _colours.Good, 0.3f);
			_skin.Text(box, row.Title, 22, 6, width - 190, 34, 23, _colours.Ink, TextAnchor.MiddleLeft, true, false);
			_skin.Text(box, row.Money, width - 162, 6, 146, 34, 24, row.Negative ? _colours.Bad : _colours.Ink, TextAnchor.MiddleRight, true, false);
			var right = row.Action != null || row.Done != null ? 214f : 22f;
			_skin.Text(box, row.About, 22, 38, width - 22 - right, 24, 19, _colours.Muted, TextAnchor.MiddleLeft, false, false);
			_skin.Text(box, row.When, 22, 62, width - 22 - right, 24, 18, _colours.Muted, TextAnchor.MiddleLeft, false, false);
			if (row.Action != null) _skin.Button(box, "Handle activity " + row.Id, row.Action, width - 198, 44, 184, 40, true, 19, () => Pressed?.Invoke(row.Id));
			else if (row.Done != null) _skin.Text(box, row.Done, width - 198, 48, 182, 32, 19, _colours.Muted, TextAnchor.MiddleRight, false, false);
		}

		RectTransform Scroll(float top, float inside)
		{
			var height = _height - top;
			var window = _skin.Card("Scroll", _root, 0, top, _width, height, Color.clear, 1f);
			window.gameObject.AddComponent<RectMask2D>();
			var list = _skin.Card("List", window, 0, 0, _width, Mathf.Max(inside, height), Color.clear, 1f);
			var scroll = window.gameObject.AddComponent<ScrollRect>();
			scroll.content = list;
			scroll.viewport = window;
			scroll.horizontal = false;
			scroll.movementType = ScrollRect.MovementType.Clamped;
			scroll.scrollSensitivity = 40f;
			scroll.verticalNormalizedPosition = _scrolled;
			scroll.onValueChanged.AddListener(at => _scrolled = at.y);
			if (inside <= height) return list;
			// A thin bar tells that there is more below.
			var size = height * height / inside;
			var bar = _skin.Card("Bar", window, _width - 6, 0, 6, size, _colours.Muted, 0.2f);
			bar.GetComponent<Image>().raycastTarget = false;
			void Put(float at) => bar.anchoredPosition = new Vector2(_width - 6, -(1f - Mathf.Clamp01(at)) * (height - size));
			Put(_scrolled);
			scroll.onValueChanged.AddListener(at => Put(at.y));
			return list;
		}
	}
}
