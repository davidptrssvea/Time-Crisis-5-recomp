#pragma once

// The cabinet menus receive Scaleform mouse events separately from the weapon axes.
namespace TC5MenuAim
{
    inline const unsigned char* gameImage;
    constexpr size_t WorldAddress = 0x184c088;
    constexpr size_t EngineAddress = 0x185be18;
    constexpr size_t NameTableAddress = 0x17bce70;

    template <class T>
    inline T Field(const void* object, size_t offset)
    {
        T value;
        std::memcpy(&value, static_cast<const unsigned char*>(object) + offset, sizeof(value));
        return value;
    }

    inline void Install(const unsigned char* image, size_t imageSize)
    {
        // Validate the shipping build's Scaleform mouse button dispatch and the
        // engine routine that dispatches and caches a mouse move before using its layout.
        constexpr unsigned char clickPosition[] = { 0x66, 0x0f, 0x6e, 0x86, 0x08, 0x02, 0x00, 0x00 };
        constexpr unsigned char movePosition[] = { 0x48, 0x89, 0x83, 0x08, 0x02, 0x00, 0x00 };
        if (imageSize <= EngineAddress + sizeof(void*) ||
            std::memcmp(image + 0x99d43a, clickPosition, sizeof(clickPosition)) ||
            std::memcmp(image + 0x99db97, movePosition, sizeof(movePosition))) return;
        gameImage = image;
    }

    inline bool InArcadeMenu()
    {
        auto world = Field<const void*>(gameImage, WorldAddress);
        if (!world) return false;
        auto map = Field<const void*>(world, 0x40); // UObject::Outer of the active world
        auto names = Field<const void* const*>(gameImage, NameTableAddress);
        if (!map || !names) return false;
        auto entry = names[Field<unsigned>(map, 0x48)]; // UObject::Name index
        if (!entry) return false;
        const auto text = static_cast<const unsigned char*>(entry) + 0x14;
        return (Field<unsigned char>(entry, 8) & 1)
            ? _wcsicmp(reinterpret_cast<const wchar_t*>(text), L"tc5_attract") == 0
            : _stricmp(reinterpret_cast<const char*>(text), "tc5_attract") == 0;
    }

    struct MouseMoveEvent
    {
        unsigned type = 1;
        unsigned modifiers = 0;
        float x;
        float y;
        float wheel = 0;
        unsigned button = 0;
        unsigned mouseIndex = 0;
    };
    static_assert(sizeof(MouseMoveEvent) == 28, "Scaleform mouse event layout");

    inline void MoveMovies(void* engine, size_t listOffset, const MouseMoveEvent& move)
    {
        auto movies = Field<void* const*>(engine, listOffset);
        const auto count = Field<int>(engine, listOffset + sizeof(void*));
        for (int index = 0; index < count; ++index) {
            auto movie = movies[index];
            if (!movie || !Field<int>(movie, 0x58) || !Field<int>(movie, 0x68)) continue;
            auto view = Field<void*>(movie, 0x3c);
            if (!view) continue;
            auto vtable = Field<const void*>(view, 0);
            using HandleEvent = unsigned (*)(void*, const MouseMoveEvent&);
            Field<HandleEvent>(vtable, 0x110)(view, move);
        }
    }

    inline void Move(const POINT& point)
    {
        if (!gameImage || !InArcadeMenu()) return;
        auto engine = Field<void*>(gameImage, EngineAddress);
        if (!engine) return;

        // InputKey uses these cached pixels to construct its mouse-down or
        // mouse-up event. Also update the movies so their visible cursor agrees.
        std::memcpy(static_cast<unsigned char*>(engine) + 0x208, &point, sizeof(point));
        MouseMoveEvent move{};
        move.x = static_cast<float>(point.x);
        move.y = static_cast<float>(point.y);
        MoveMovies(engine, 0x1c, move);
        MoveMovies(engine, 0xe4, move);
    }
}
