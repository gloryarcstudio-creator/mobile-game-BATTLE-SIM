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
            bool two = Ui.W > Ui.H; float w = two ? Mathf.Min((a.width - Gap) / 2, 440) : Mathf.Min(a.width, 460), left = two ? a.center.x - w - Gap / 2 : a.center.x - w / 2, x = left, y = a.y + 6; const float row = 74; int n = 0; // on a low screen in two columns
            void Row(string icon, string name, string about, bool on, bool able, Action<bool> set)
            {
                x = left + (two ? n % 2 * (w + Gap) : 0); var r = new Rect(x, y, w, row - Gap); if (!two || n % 2 == 1) y += row; n++; bool hit = Ui.Button(r, "", Ui.Kind.Card) && able; var old = GUI.color; if (!able) GUI.color = new Color(1, 1, 1, .45f);
                Ui.Icon(new Rect(r.x + 14, r.y + 14, 36, 36), icon); Ui.Text(new Rect(r.x + 62, r.y + 9, w - 150, 24), name, 17, Ui.Navy, TextAnchor.MiddleLeft); Ui.Text(new Rect(r.x + 62, r.y + 32, w - 150, 22), about, 12.5f * Mathf.Min(1, (w - 152) / Mathf.Max(1, Ui.Wide(about, 12.5f, true))), Ui.Soft, TextAnchor.MiddleLeft, true);
                var s = new Rect(r.xMax - 76, r.y + 15, 62, 34); Ui.Panel(s, on ? Ui.Kind.Green : Ui.Kind.Grey); Ui.Panel(new Rect(on ? s.xMax - 32 : s.x + 2, s.y + 1, 30, 30), Ui.Kind.Cream); GUI.color = old; if (hit) set(!on);
            }
            Row("sound", "Звук", "Бой, кнопки, победа и поражение", sounds.SoundOn, true, v => sounds.SoundOn = v);
            Row("note", "Музыка", "Своя мелодия в меню и своя в бою", sounds.MusicOn && sounds.SoundOn, sounds.SoundOn, v => sounds.MusicOn = v);
            bool able = Buzz.Able; Row("buzz", "Вибрация", able ? "Толчок в начале боя, при взрывах и в конце" : "Это устройство не умеет вибрировать", Buzz.On && able, able, v => { Buzz.On = v; if (v) Buzz.Sample(); });
            Row("leaf", "Погода и зверьки", "Листья, снег, птицы, зайцы", weather.On, true, v => weather.On = v);
            Row("speech", "Надписи в бою", "«Первая кровь!», «За борт!»", shoutsOn, true, v => { shoutsOn = v; Keep(ShoutsKey, v); });
            Row("shade", "Тени", "Без них телефону легче", ShadowsOn, true, v => { ShadowsOn = v; Keep(ShadowsKey, v); });
            Row("dial", "Беречь плавность", "Проще вид, если телефон не успевает", EaseOn, true, v => EaseOn = v);
        }
    }
}
