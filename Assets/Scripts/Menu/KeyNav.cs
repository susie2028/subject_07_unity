// 키보드만으로 메뉴 조작: 이 컴포넌트를 창(또는 버튼 묶음)에 붙이면
//   - 켜질 때 첫 버튼을 골라 둔다 (선택된 버튼은 마우스를 올린 것처럼 밝아짐)
//   - 위/아래(방향키·W/S)로 줄 이동, 같은 줄의 버튼은 왼쪽/오른쪽, 음량 바는 왼쪽/오른쪽으로 크기 조절
//   - Space / Enter 로 누르기 (Unity EventSystem 의 Submit)
//   - 창이 여러 개 겹치면 가장 나중에 켜진 창만 움직인다. 창이 닫히면 아래 창으로 돌아감
//   - 마우스를 올리면 그 버튼이 선택된다 (키보드와 마우스 표시가 따로 놀지 않게)
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Specimen07
{
    public class KeyNav : MonoBehaviour
    {
        static readonly List<KeyNav> stack = new List<KeyNav>();
        public static KeyNav Top { get { return stack.Count > 0 ? stack[stack.Count - 1] : null; } }

        public Selectable first;          // 켜질 때 고를 버튼 (비우면 맨 위 왼쪽)
        List<Selectable> items = new List<Selectable>();
        int dirtyFrame = -1;

        void OnEnable()
        {
            stack.Remove(this); stack.Add(this);
            Refresh();
        }

        void OnDisable()
        {
            stack.Remove(this);
            var es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject != null && es.currentSelectedGameObject.transform.IsChildOf(transform))
                es.SetSelectedGameObject(null);
            if (Top != null) Top.Refresh();
        }

        // 버튼이 바뀌었을 때 (다음 프레임에 다시 묶음)
        public void Refresh() { dirtyFrame = Time.frameCount; }

        void LateUpdate()
        {
            if (Top != this) return;
            var es = EventSystem.current;
            if (es == null) return;
            if (dirtyFrame >= 0 && Time.frameCount > dirtyFrame) { dirtyFrame = -1; Rebuild(); SelectFirst(); return; }
            var cur = es.currentSelectedGameObject;
            if (cur == null || !cur.activeInHierarchy || !cur.transform.IsChildOf(transform) || !IsUsable(cur.GetComponent<Selectable>()))
            {
                if (dirtyFrame < 0) { Rebuild(); SelectFirst(); }
            }
        }

        static bool IsUsable(Selectable s) { return s != null && s.isActiveAndEnabled && s.interactable; }

        // 가장 가까운 KeyNav 가 나인 것만 (안쪽 창의 버튼은 그 창이 맡음)
        bool Mine(Component c)
        {
            for (var t = c.transform; t != null; t = t.parent)
            {
                var k = t.GetComponent<KeyNav>();
                if (k != null) return k == this;
            }
            return false;
        }

        void Rebuild()
        {
            items = GetComponentsInChildren<Selectable>(false).Where(s => IsUsable(s) && Mine(s)).ToList();
            // 줄 나누기: 화면 높이가 비슷한 것끼리 (위 → 아래, 왼쪽 → 오른쪽)
            var rows = new List<List<Selectable>>();
            foreach (var s in items.OrderByDescending(s => Center(s).y))
            {
                var row = rows.LastOrDefault();
                if (row != null && Mathf.Abs(Center(row[0]).y - Center(s).y) < 24) row.Add(s);
                else rows.Add(new List<Selectable> { s });
            }
            foreach (var r in rows) r.Sort((a, b) => Center(a).x.CompareTo(Center(b).x));
            items = rows.SelectMany(r => r).ToList();
            for (int ri = 0; ri < rows.Count; ri++)
            {
                var up = rows[(ri - 1 + rows.Count) % rows.Count];
                var down = rows[(ri + 1) % rows.Count];
                for (int ci = 0; ci < rows[ri].Count; ci++)
                {
                    var s = rows[ri][ci];
                    var nav = new Navigation { mode = Navigation.Mode.Explicit };
                    nav.selectOnUp = rows.Count > 1 ? Nearest(up, Center(s).x) : null;
                    nav.selectOnDown = rows.Count > 1 ? Nearest(down, Center(s).x) : null;
                    if (!(s is Slider))   // 바는 왼쪽/오른쪽으로 값을 바꾼다
                    {
                        nav.selectOnLeft = ci > 0 ? rows[ri][ci - 1] : null;
                        nav.selectOnRight = ci < rows[ri].Count - 1 ? rows[ri][ci + 1] : null;
                    }
                    s.navigation = nav;
                    if (s.GetComponent<HoverSelect>() == null) s.gameObject.AddComponent<HoverSelect>();
                }
            }
        }

        static Vector2 Center(Selectable s)
        {
            var rt = s.transform as RectTransform;
            if (rt == null) return s.transform.position;
            var c = new Vector3[4]; rt.GetWorldCorners(c);
            return (c[0] + c[2]) * 0.5f;
        }

        static Selectable Nearest(List<Selectable> row, float x)
        {
            Selectable best = null; float bd = float.MaxValue;
            foreach (var s in row) { float d = Mathf.Abs(Center(s).x - x); if (d < bd) { bd = d; best = s; } }
            return best;
        }

        void SelectFirst()
        {
            var es = EventSystem.current;
            if (es == null) return;
            var pick = IsUsable(first) && Mine(first) ? first : items.FirstOrDefault();
            es.SetSelectedGameObject(pick != null ? pick.gameObject : null);
        }

        // 이 창에서 처음 고를 버튼을 바꾸고 바로 선택
        public void Select(Selectable s)
        {
            first = s;
            var es = EventSystem.current;
            if (es != null && IsUsable(s)) es.SetSelectedGameObject(s.gameObject);
        }
    }

    // 이게 붙은 버튼만 선택되면 양옆으로 늘어난다 (메인 메뉴 버튼). 나머지(창 안 버튼)는 색으로만
    public class SelectStretch : MonoBehaviour {}

    // 마우스를 올리면 그 버튼을 선택 상태로 (키보드 선택 표시와 하나로)
    // 선택된 버튼은 글자가 연보라로, 바탕이 밝게. SelectStretch 가 붙은 메인 메뉴 버튼은 양옆으로 길어진다
    // (레이아웃이 버튼 크기를 정하므로, 버튼 대신 뒤에 같은 그림의 띠를 깔아서 늘린다)
    public class HoverSelect : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
    {
        const float EXTRA = 80, SPEED = 14;   // SimpleMenuButton 의 hoverExtra, speed 와 같게
        static readonly Color TEXT_HOVER = new Color(0.82f, 0.70f, 1f, 1f);

        bool on; float k;
        Image baseImg, band; Text label; Color labelColor; bool skip, ready, colorOnly; float baseAlpha = 1;

        void Setup()
        {
            if (ready) return;
            ready = true;
            skip = GetComponent<SimpleMenuButton>() != null || GetComponent<Slider>() != null || GetComponent<PixelToggle>() != null;   // 메인 메뉴 띠 버튼은 스스로 늘어남
            if (skip) return;
            baseImg = GetComponent<Image>();
            label = GetComponentInChildren<Text>();
            if (baseImg == null || baseImg.sprite == null) { skip = true; return; }
            baseAlpha = baseImg.color.a;
            colorOnly = GetComponent<SelectStretch>() == null;   // 창 안 버튼은 늘어나지 않고 글자색·밝기로만
            if (colorOnly) return;
            var rt = new GameObject("SelectBand", typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(transform, false); rt.SetSiblingIndex(0);   // 글자 뒤
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            band = rt.gameObject.AddComponent<Image>();
            band.sprite = baseImg.sprite; band.type = baseImg.type; band.pixelsPerUnitMultiplier = baseImg.pixelsPerUnitMultiplier;
            band.color = Color.white; band.raycastTarget = false; band.enabled = false;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            var s = GetComponent<Selectable>();
            if (s != null && s.interactable && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnSelect(BaseEventData e) { Setup(); if (skip) return; if (label != null && k <= 0) labelColor = label.color; on = true; }
        public void OnDeselect(BaseEventData e) { on = false; }

        // 글자색을 코드에서 바꾸는 버튼(미니맵 켜짐/꺼짐)은 이걸로: 선택이 풀리면 이 색으로 돌아감
        public void SetLabelColor(Color c)
        {
            labelColor = c;
            if (label == null) label = GetComponentInChildren<Text>();
            if (label != null && !on && k <= 0) label.color = c;
        }

        void Update()
        {
            if (skip || (band == null && !colorOnly)) return;
            if (!on && k <= 0) return;
            k = Mathf.MoveTowards(k, on ? 1 : 0, Time.unscaledDeltaTime * SPEED);
            float ease = 1 - (1 - k) * (1 - k);
            if (colorOnly)
            {
                if (label != null) label.color = Color.Lerp(labelColor, TEXT_HOVER, ease);
                return;
            }
            float x = EXTRA / 2 * ease;
            band.rectTransform.offsetMin = new Vector2(-x, 0); band.rectTransform.offsetMax = new Vector2(x, 0);
            band.enabled = k > 0.001f;
            // 늘어나는 동안은 띠가 버튼 대신 보인다. 버튼 그림은 끄지 않고 투명하게만 (끄면 클릭을 못 받음)
            if (baseImg != null) { var c = baseImg.color; c.a = band.enabled ? 0 : baseAlpha; baseImg.color = c; }
            if (label != null) label.color = on ? Color.Lerp(labelColor, TEXT_HOVER, ease) : (k <= 0 ? labelColor : Color.Lerp(labelColor, TEXT_HOVER, ease));
        }

        void OnDisable()
        {
            on = false; k = 0;
            if (band != null) band.enabled = false;
            if (baseImg != null) { var c = baseImg.color; c.a = baseAlpha; baseImg.color = c; }
            if (label != null && ready && !skip && labelColor.a > 0) label.color = labelColor;
        }
    }
}
