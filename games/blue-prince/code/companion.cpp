#include "translated.h"
#include "blueprint.h"
#include "days.h"
#include "house.h"
#include "rooms.h"
#include "second.h"

enum { LOOK = 12, BEGAN = 0 };
struct Shown { void (*open)(); void (*show)(bool); void (*update)(); Page (*tapped)(draw::Point); };
static const Shown PAGES[] = {
    { blueprint::open, blueprint::show, blueprint::update, blueprint::tapped },
    { rooms::open, rooms::show, rooms::update, rooms::tapped },
    { days::open, days::show, days::update, days::tapped },
};
void o_1f68620(S*);
void keep_pace();

static void companion()
{
    static bool opened, open;
    static int frame;
    static Page page = Page::BLUEPRINT;
    draw::settle();
    const bool connected = second::connected();
    if (++frame % LOOK == 0)
    {
        keep_pace();
        open = connected && house::open();
    }
    if (!open || !house::inside()) return;
    if (!opened)
    {
        draw::open(house::map());
        for (const Shown& one : PAGES) one.open();
        for (const Shown& one : PAGES) one.show(&one == PAGES);
        opened = true;
    }
    second::Touch touch;
    while (second::touched(touch))
    {
        if (touch.phase != BEGAN) continue;
        const Page next = PAGES[(int)page].tapped({ touch.x, touch.y });
        if (next == page) continue;
        PAGES[(int)page].show(false);
        PAGES[(int)next].show(true);
        page = next;
    }
    PAGES[(int)page].update();
}

void g_1f68620(S* s)
{
    o_1f68620(s);
    companion();
}
