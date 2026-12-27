using System.Collections.Generic;
using ITKamianets.Engine.Input;
using ITKamianets.Engine.TopDown;
using UnityEngine;
using UnityEngine.EventSystems;

namespace WebArtWork.CoffeeShop
{
	/// <summary>
	/// The see-through area behind the screens: drag with the mouse or a finger to move the overhead camera, pinch to zoom.
	/// Keys and the wheel are handled by <see cref="OverheadCamera"/> itself; pointers come from 3d-unity-input through the event system.
	/// </summary>
	public sealed class CameraPad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
	{
		public OverheadCamera Camera;
		public Camera Lens;

		readonly Dictionary<int, Vector2> _fingers = new Dictionary<int, Vector2>();
		float _spread;

		void OnDisable() => _fingers.Clear();

		public void OnPointerDown(PointerEventData data)
		{
			if (!Camera.enabled) return;
			_fingers[data.pointerId] = data.position;
			_spread = Spread();
		}

		public void OnPointerUp(PointerEventData data)
		{
			_fingers.Remove(data.pointerId);
			_spread = Spread();
		}

		public void OnDrag(PointerEventData data)
		{
			if (!_fingers.TryGetValue(data.pointerId, out var before)) return;
			_fingers[data.pointerId] = data.position;

			if (_fingers.Count >= 2)
			{
				var spread = Spread();
				if (_spread > 1f && spread > 1f) Camera.Distance = Mathf.Clamp(Camera.Distance * _spread / spread, Camera.MinDistance, Camera.MaxDistance);
				_spread = spread;
				return;
			}

			// The ground stays under the finger.
			if (!Camera.TryGroundPoint(before, out var from) || !Camera.TryGroundPoint(data.position, out var to)) return;
			var focus = Camera.Focus + from - to;
			var bounds = Camera.Bounds;
			focus.x = Mathf.Clamp(focus.x, bounds.xMin, bounds.xMax);
			focus.z = Mathf.Clamp(focus.z, bounds.yMin, bounds.yMax);
			Camera.Focus = focus;
		}

		public void Zoom(float metres) => Camera.Distance = Mathf.Clamp(Camera.Distance + metres, Camera.MinDistance, Camera.MaxDistance);

		float Spread()
		{
			if (_fingers.Count < 2) return 0f;
			var first = true;
			var a = Vector2.zero;
			foreach (var finger in _fingers.Values)
			{
				if (!first) return Vector2.Distance(a, finger);
				a = finger;
				first = false;
			}
			return 0f;
		}

		/// <summary>True where zoom buttons are needed because there is no wheel.</summary>
		public static bool IsTouch => EngineInput.Default.Scheme == InputScheme.Touch;
	}
}
