"""Pack the Blender renders into Unity's eight-direction RGBA atlases."""

from pathlib import Path
from PIL import Image, ImageDraw


SOURCE = Path("Temp/Sphinx Guardian Renders")
DESTINATION = Path("Assets/The Archer/Sprites/Sprites Sheet/Sphinx Guardian")
FRAMES = {"Idle": 6, "Idle_Combat": 6, "Walk": 8, "Attack_01": 9, "Attack_02": 9, "Hurt": 5, "Death": 10}
DIRECTIONS = ("N", "NE", "E", "SE", "S", "SW", "W", "NW")
CELL_SIZE = 320


def read_frame(clip, direction, frame):
    path = SOURCE / clip / f"{direction}_{frame:02d}.png"
    with Image.open(path) as image:
        if image.size != (CELL_SIZE, CELL_SIZE) or image.mode != "RGBA":
            raise ValueError(f"Incorrect format for {path}")
        rgba = image.copy()
    bounds = rgba.getchannel("A").getbbox()
    if bounds is None or min(bounds[0], bounds[1], CELL_SIZE-bounds[2], CELL_SIZE-bounds[3]) < 2:
        raise ValueError(f"Empty or clipped frame {path}: {bounds}")
    return rgba


def pack(clip, frame_count):
    atlas = Image.new("RGBA", (CELL_SIZE * frame_count, CELL_SIZE * len(DIRECTIONS)))
    for direction in range(len(DIRECTIONS)):
        for frame in range(frame_count):
            atlas.paste(read_frame(clip, direction, frame), (frame * CELL_SIZE, direction * CELL_SIZE))
    atlas.save(DESTINATION / f"{clip}.png", compress_level=6)
    print(f"{clip} — {frame_count} × {len(DIRECTIONS)} frames in {atlas.width}×{atlas.height} px")


def preview():
    visible = (("Idle", 0), ("Idle_Combat", 2), ("Walk", 2), ("Attack_01", 4),
               ("Attack_02", 5), ("Hurt", 2), ("Death", 9))
    tile = 160
    heading = 130
    sheet = Image.new("RGB", (heading + tile * len(DIRECTIONS), 40 + tile * len(visible)), (24, 30, 40))
    draw = ImageDraw.Draw(sheet)
    draw.text((15, 14), "SPHINX GUARDIAN", fill="#f2c566")
    for direction, label in enumerate(DIRECTIONS):
        draw.text((heading + tile*direction + tile//2, 14), label, anchor="mm", fill="#c4d5e0")
    for row, (clip, index) in enumerate(visible):
        y = 40 + row*tile
        draw.text((15, y+tile//2), clip.replace("_", " "), fill="#c4d5e0")
        for direction in range(len(DIRECTIONS)):
            x = heading + tile*direction
            draw.rectangle((x+2,y+2,x+tile-3,y+tile-3), fill="#202936", outline="#384457")
            frame = read_frame(clip, direction, index).resize((tile,tile), Image.Resampling.LANCZOS)
            sheet.paste(frame, (x,y), frame)
    sheet.save(SOURCE / "Sphinx Guardian Contact Sheet.png")


if __name__ == "__main__":
    DESTINATION.mkdir(parents=True, exist_ok=True)
    for clip, frame_count in FRAMES.items():
        pack(clip, frame_count)
    preview()
