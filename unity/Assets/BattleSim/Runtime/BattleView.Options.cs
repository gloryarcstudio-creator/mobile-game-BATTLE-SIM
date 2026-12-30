using System;
using UnityEngine;

namespace BattleSim
{
    /// <summary>The settings: switches, each kept between visits.</summary>
    public sealed partial class BattleView
    {
        void OptionsGUI()
        {
            var a = Head("Настройки", out bool back); if (back) { mode = Mode.Menu; return; }
            float w = Mathf.Min(a.width, 460), x = a.center.x - w / 2, y = a.y + 6; const float row = 74;
            void Row(string icon, string name, string about, bool on, bool able, Action<bool> set)
            {
                var r = new Rect(x, y, w, row - Gap); y += row; bool hit = Ui.Button(r, "", Ui.Kind.Card) && able; var old = GUI.color; if (!able) GUI.color = new Color(1, 1, 1, .45f);
                Ui.Icon(new Rect(r.x + 14, r.y + 14, 36, 36), icon); Ui.Text(new Rect(r.x + 62, r.y + 9, w - 150, 24), name, 17, Ui.Navy, TextAnchor.MiddleLeft); Ui.Text(new Rect(r.x + 62, r.y + 32, w - 150, 22), about, 12.5f, Ui.Soft, TextAnchor.MiddleLeft, true);
                var s = new Rect(r.xMax - 76, r.y + 15, 62, 34); Ui.Panel(s, on ? Ui.Kind.Green : Ui.Kind.Grey); Ui.Panel(new Rect(on ? s.xMax - 32 : s.x + 2, s.y + 1, 30, 30), Ui.Kind.Cream); GUI.color = old; if (hit) set(!on);
            }
            Row("sound", "Звук", "Бой, кнопки, победа и поражение", sounds.SoundOn, true, v => sounds.SoundOn = v);
            Row("note", "Музыка", "Своя мелодия в меню и своя в бою", sounds.MusicOn && sounds.SoundOn, sounds.SoundOn, v => sounds.MusicOn = v);
        }
    }
}
