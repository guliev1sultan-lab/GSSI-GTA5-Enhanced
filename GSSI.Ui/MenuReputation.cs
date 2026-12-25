using GssiLife;
using GSSI.Core;

namespace GSSI.Ui;

public partial class Menu
{
	private float repDropUntil;

	private void RepStrip(float x, float y, float w)
	{
		if (!Reputation.Ready) return;
		Col gold = new Col(201, 162, 39);
		const float h = 84f;
		Gfx.Rect(x, y, w, h, Theme.Surface);
		Gfx.Rect(x, y, 6f, h, gold);
		int lv = Reputation.Level;
		Gfx.TextFit("Репутация: " + Reputation.LevelName(lv) + "   (" + Reputation.Points + ")", x + 22f, y + 8f, 400f, 0.32f, gold);
		float bw = 400f;
		Gfx.Rect(x + 22f, y + 44f, bw, 10f, Theme.Off);
		Gfx.Rect(x + 22f, y + 44f, bw * Reputation.Progress, 10f, gold);
		string next = Reputation.NextName;
		Gfx.TextFit(next != null ? ("до «" + next + "»: " + Reputation.ToNext) : "высший уровень", x + 22f, y + 58f, 400f, 0.28f, Theme.Muted);
		float tx = x + 22f + bw + 30f;
		float bx = x + w - 250f;
		string perks = Reputation.Perks(lv);
		if (Reputation.IsMafiaMine()) perks = "Ваша банда — мафиозная Семья: крышевание районов, подкуп полиции, бойцы в броне. " + perks;
		Gfx.ParagraphMax(perks, tx, y + 10f, bx - tx - 20f, 0.28f, Theme.Muted, 3);
		if (Reputation.IsMafiaMine())
		{
			bool confirm = Ui.Time < repDropUntil;
			if (Ui.Button("rep.drop", bx, y + 20f, 230f, 44f, confirm ? "Точно? Нажмите ещё" : "Снова обычная банда", BtnStyle.Ghost, enabled: true, 0.28f))
			{
				if (confirm) { Reputation.DropMafia(); repDropUntil = 0f; }
				else repDropUntil = Ui.Time + 3f;
			}
		}
		else if (Reputation.HasGang())
		{
			bool can = Reputation.CanBecomeMafia();
			if (Ui.Button("rep.mafia", bx, y + 20f, 230f, 44f, can ? "Стать мафией" : ("Мафия — с «" + Reputation.LevelName(Reputation.MafiaLevel) + "»"), can ? BtnStyle.Primary : BtnStyle.Ghost, can, 0.28f))
			{
				string err = Reputation.BecomeMafia();
				if (err != null) Toast.Show("Репутация", err, Theme.Accent);
			}
		}
		else
		{
			Gfx.ParagraphMax(lv >= Reputation.MafiaLevel ? "Создадите банду — она сразу станет Семьёй." : "Банды нет — банды вас не трогают.", bx, y + 14f, 230f, 0.28f, Theme.Muted, 3);
		}
	}
}
