// SHOOTER: a placeholder until the game is written -- its sheet's sprites in a row, and the bezel's name.
#include "ARCKIT.H"

namespace ArcKit {
namespace {
class Placeholder : public Game {
  public:
    Placeholder() : Game(224, 288) {}
    Sheet sheet;
    int frame = 0;
    void Tick() override {
        screen.Clear(0);
        const uint8_t white = sheet.Nearest(240, 240, 240);
        Font::Centre(screen, 20, "SAUCER GAME", white, 2);
        int x = 16, y = 60;
        for (int i = 0; i < sheet.Count(); i++) {
            const Sprite &s = sheet[i];
            if (x + s.w > screen.w - 8) x = 16, y += 34;
            screen.Draw(s, x + s.ox, y + s.oy);
            x += s.w + 4;
        }
        if ((frame++ / 30) % 2) Font::Centre(screen, 260, "PRESS FIRE", white);
        if (Pressed(ARC_BTN_FIRE)) synth.Play(0, Tune(Wave::Square, "C5 E5 G5 C6", 70, 0.5f));
    }
    const uint8_t *Palette() const override { return sheet.Palette(); }
    const char *Title() const override { return "SAUCER GAME"; }
    const char *Byline() const override { return "BALDINO AGAINST THE ESMERS"; }
};
} // namespace

std::unique_ptr<Game> MakeShooter(const Env &env) {
    auto g = std::make_unique<Placeholder>();
    if (!g->sheet.Load(env.data + "/SHOOTER.SPR")) return nullptr;
    return g;
}
} // namespace ArcKit
