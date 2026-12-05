"""Render the Sphinx Guardian's eight-direction sprites using Blender 5.2+.

From the project root:
    blender -b --factory-startup --python "Tools/Sphinx Guardian/render_sphinx.py"
    python "Tools/Sphinx Guardian/pack_sphinx.py"
Pass -- --preview to Blender for one still from each direction.
"""

from pathlib import Path
from math import cos, pi, radians, sin
import sys

import bpy
from mathutils import Vector


FRAMES = {"Idle": 6, "Idle_Combat": 6, "Walk": 8, "Attack_01": 9, "Attack_02": 9, "Hurt": 5, "Death": 10}
SIZE = 320
ORTHO_SCALE = 7.25
PIVOT_Y = 0.32
ELEVATION = radians(33)
OUTPUT = Path.cwd() / "Temp" / "Sphinx Guardian Renders"

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)


def material(name, color, roughness=.42, metallic=0, variation=0):
    result = bpy.data.materials.new(name)
    result.diffuse_color = (*color, 1)
    result.use_nodes = True
    nodes = result.node_tree.nodes
    shader = nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1)
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    if variation:
        noise = nodes.new("ShaderNodeTexNoise")
        noise.inputs["Scale"].default_value = 6.0
        noise.inputs["Detail"].default_value = 2.75
        ramp = nodes.new("ShaderNodeValToRGB")
        ramp.color_ramp.elements[0].position = .18
        ramp.color_ramp.elements[0].color = (*(value * (1 - variation) for value in color), 1)
        ramp.color_ramp.elements[1].position = .83
        ramp.color_ramp.elements[1].color = (*(min(value * (1 + variation), 1) for value in color), 1)
        result.node_tree.links.new(noise.outputs["Fac"], ramp.inputs["Fac"])
        result.node_tree.links.new(ramp.outputs["Color"], shader.inputs["Base Color"])
    return result


basalt = material("Midnight basalt", (.022, .059, .114), .48, .17, .30)
sand = material("Sun-baked stone", (.52, .275, .097), .65, .00, .31)
gold = material("Chased pharaonic gold", (.91, .47, .045), .41, .58, .18)
brass = material("Weathered gold trim", (.40, .173, .039), .48, .44, .21)
lapis = material("Polished lapis", (.019, .056, .32), .38, .25, .22)
turquoise = material("Inlaid turquoise", (.010, .271, .31), .39, .25, .18)
ivory = material("Obsidian claw", (.036, .045, .071), .34, .11, .10)
coal = material("Obsidian lines", (.008, .012, .021), .59, .13)
gem = material("Sovereign teal crystal", (.025, .54, .59), .29, .36)
lightglass = material("Incandescent cyan", (.035, .61, .82), .27, .22)
sunstone = material("Solar carnelian", (.82, .22, .021), .33, .25)
for glowing, intensity in [(gem, 1.2), (lightglass, 3.3)]:
    surface = glowing.node_tree.nodes.get("Principled BSDF")
    surface.inputs["Emission Color"].default_value = glowing.diffuse_color
    surface.inputs["Emission Strength"].default_value = intensity


def empty(name, location=(0, 0, 0), parent=None):
    obj = bpy.data.objects.new(name, None)
    bpy.context.collection.objects.link(obj)
    obj.parent = parent
    obj.location = location
    return obj


def shade(obj, mat, parent=None):
    obj.parent = parent
    obj.data.materials.append(mat)
    return obj


def ellipsoid(name, at, size, mat, parent=None, segments=24, rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=segments, ring_count=rings, location=at)
    obj = bpy.context.object
    obj.name = name
    obj.scale = size
    for poly in obj.data.polygons:
        poly.use_smooth = True
    return shade(obj, mat, parent)


def surface(name, vertices, faces, mat, parent=None, rounded=0, smooth=False):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    if smooth:
        for poly in mesh.polygons:
            poly.use_smooth = True
    if rounded:
        bevel = obj.modifiers.new("Worn edges", "BEVEL")
        bevel.width = rounded
        bevel.segments = 2
        normals = obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
        normals.keep_sharp = True
    return shade(obj, mat, parent)


def loft(name, sections, mat, parent=None, points=20):
    vertices = [(x + width * cos(2 * pi * side / points), y, z + height * sin(2 * pi * side / points))
                for x, y, z, width, height in sections for side in range(points)]
    faces = [tuple(range(points))]
    for base in range(0, len(vertices) - points, points):
        for side in range(points):
            here, after = base + side, base + (side + 1) % points
            faces.append((here, here + points, after + points, after))
    faces.append(tuple(reversed(range(len(vertices) - points, len(vertices)))))
    return surface(name, vertices, faces, mat, parent, smooth=True)


def tube(name, points, radius, mat, parent=None, bevel_steps=3):
    curve = bpy.data.curves.new(name, "CURVE")
    curve.dimensions = "3D"
    curve.resolution_u = 8
    curve.bevel_depth = radius
    curve.bevel_resolution = bevel_steps
    spline = curve.splines.new("BEZIER")
    spline.bezier_points.add(len(points) - 1)
    for index, position in enumerate(points):
        handle = spline.bezier_points[index]
        handle.co = position
        handle.handle_left_type = handle.handle_right_type = "AUTO"
    obj = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(obj)
    return shade(obj, mat, parent)


def plate(name, outline, offset, mat, parent=None, bevel=.035):
    """Thick engraved plate from a contour in the object's local coordinates."""
    count = len(outline)
    shifted = [(x + offset[0], y + offset[1], z + offset[2]) for x, y, z in outline]
    sides = [(i, (i + 1) % count, count + (i + 1) % count, count + i) for i in range(count)]
    return surface(name, outline + shifted, [tuple(range(count)), tuple(reversed(range(count, count * 2))), *sides],
                   mat, parent, bevel)


def diamond(name, at, width, height, depth, mat, parent=None):
    x, y, z = at
    outline = [(x, y, z + height), (x + width, y, z), (x, y, z - height), (x - width, y, z)]
    v = [*outline, (x, y + depth, z), (x, y - depth, z)]
    f = [(index, (index + 1) % 4, tip) for index in range(4) for tip in (4, 5)]
    return surface(name, v, f, mat, parent)


body = empty("Sphinx | torso root")
loft("Sculpted lion body", [(0,-1.93,1.14,.23,.34), (0,-1.73,1.18,.55,.57), (0,-1.24,1.25,.73,.69),
                            (0,-.6,1.25,.69,.59), (0,.08,1.25,.66,.61), (0,.61,1.31,.77,.78),
                            (0,1.13,1.35,.79,.81), (0,1.47,1.36,.50,.66), (0,1.58,1.44,.27,.45)], sand, body)
loft("Chest plinth", [(0,.78,1.39,.69,.73), (0,1.25,1.40,.77,.77), (0,1.55,1.43,.5,.62),
                     (0,1.68,1.51,.29,.42)], basalt, body)
loft("Sphinx neck", [(0,.66,1.56,.62,.60), (0,.94,1.83,.61,.69), (0,1.24,1.95,.56,.60),
                    (0,1.57,1.93,.45,.35)], sand, body)

for rib in range(5):
    y = -.88 + rib * .35
    seam = [(cos(radians(angle)) * (.70 + rib * .011), y, 1.26 + sin(radians(angle)) * .63)
            for angle in range(5, 181, 30)]
    tube(f"Inlaid back arch {rib + 1}", seam, .032, brass, body)
    ellipsoid(f"Lapis spine stud {rib + 1}", (0,y,1.89), (.17,.09,.07), turquoise if rib % 2 else lapis, body, 12, 8)

for side in (-1, 1):
    for step in range(3):
        y = -1.37 + .43 * step
        x = side * .70
        outline = [(x,y-.22,1.38), (x+side*.09,y,1.62), (x+side*.11,y+.19,1.42), (x,y,1.23)]
        plate(f"Carved haunch lozenge {side} {step}", outline, (side*.03,0,0), brass, body, .017)
        ellipsoid(f"Carved haunch inlay {side} {step}", (x+side*.11,y,1.43), (.05,.095,.10), lapis, body, 12, 8)
    chevron = [(side*.68, 1.43, 1.98), (side*.52, 1.59, 1.72), (side*.30, 1.69, 1.50), (0, 1.73, 1.37)]
    tube(f"Collar exterior {side}", chevron, .072, gold, body)
    tube(f"Collar inner enamel {side}", [(x*.86,y+.02,z+.12) for x,y,z in chevron], .069, turquoise, body)
    for idx, (x,y,z) in enumerate(chevron[:-1]):
        diamond(f"Collar turquoise bead {side} {idx}", (x,y+.025,z-.11), .084, .107, .04, gem, body)
loft("Breastplate scarab", [(0,1.58,1.40,.21,.30), (0,1.72,1.41,.26,.32), (0,1.80,1.44,.14,.20)], gold, body, 14)
diamond("Scarab heart", (0,1.82,1.45), .14,.22,.09, gem, body)
ellipsoid("Scarab carnelian", (0,1.767,1.681), (.126,.086,.116), sunstone, body, 18, 12)

head = empty("Sphinx | head controls", (0,1.48,2.06), body)
loft("Pharaoh skull", [(0,-.61,.24,.17,.29), (0,-.46,.32,.44,.46), (0,-.14,.35,.56,.59),
                       (0,.19,.33,.49,.54), (0,.40,.25,.36,.47), (0,.49,.19,.28,.39)], basalt, head)
loft("Cast-gold Egyptian face", [(0,.16,.27,.36,.52), (0,.38,.30,.39,.49), (0,.59,.27,.29,.39),
                                (0,.69,.27,.19,.28), (0,.73,.40,.10,.15)], gold, head, 24)
jaw = empty("Sphinx | jaw", (0,.28,-.005), head)
loft("Sculpted chin", [(0,.19,-.002,.16,.21), (0,.37,-.03,.17,.17), (0,.46,.005,.09,.112)], brass, jaw, 14)
tube("Obsidian smile", [(-.11,.454,.063),(0,.488,.060),(.11,.454,.063)], .019, coal, jaw)
loft("Braided false beard", [(0,.40,-.32,.055,.15), (0,.50,-.24,.075,.19), (0,.54,-.17,.076,.18)], lapis, jaw, 12)
for i in range(4):
    z = -.36 + .067 * i
    tube(f"Beard golden ring {i}", [(-.053,.49,z),(0,.56,z-.025),(.053,.49,z)], .013, gold, jaw)
plate("Sharp royal nose", [(0,.68,.52),(-.092,.69,.26),(0,.84,.2),(.092,.69,.26)], (0,-.15,0), gold, head, .030)
for side in (-1, 1):
    outer = (side*.333,.61,.38)
    eye_vertices = [(side*.078,.722,.40), (side*.182,.705,.45), (side*.307,.653,.426), (side*.325,.624,.387),
                    (side*.212,.707,.353), (side*.114,.736,.362)]
    plate(f"Eye kohl {side}", eye_vertices, (0,-.035,0), coal, head, .013)
    tube(f"Luminous eye {side}", [(side*.112,.735,.394),(side*.188,.724,.404),(side*.285,.671,.397)],
         .032, lightglass, head, 4)
    tube(f"Royal brow {side}", [(side*.103,.72,.47), (side*.23,.693,.487),(side*.365,.578,.43)], .024, brass, head)
    tube(f"Eye of Horus line {side}", [outer,(side*.364,.591,.304),(side*.312,.654,.209),(side*.322,.609,.175)], .018,
         coal, head)
    ellipsoid(f"Gold cheek {side}", (side*.21,.645,.211), (.093,.034,.068), brass, head, 14, 8)

    # Long striped nemes panels sweep away from the temple, then fall against the shoulders.
    edge = [(side*.16,.13,.87),(side*.44,.05,.83),(side*.70,-.16,.59),(side*.71,-.22,.19),
            (side*.79,-.16,-.31),(side*.71,.02,-.54),(side*.40,.35,-.43),(side*.32,.42,-.05),
            (side*.33,.43,.38)]
    plate(f"Striped nemes panel {side}", edge, (0,-.16,-.015), lapis, head, .059)
    tube(f"Gilt nemes edging {side}", [(x,y+.005,z) for x,y,z in edge + edge[:1]], .045, gold, head)
    for stripe in range(7):
        t = stripe / 6
        z = .63 - t * 1.06
        inside = (side * (.314 + .075*t), .433 - .135*t, z + .025)
        middle = (side * (.57 + .065*t), .255 - .145*t, z + .009)
        outside = (side * (.68 + .10*t), -.14 - .02*sin(pi*t), z-.031)
        tube(f"Nemes rib {side} {stripe + 1}", [inside,middle,outside], .043 if stripe % 2 == 0 else .031,
             gold if stripe % 2 == 0 else turquoise, head)
    ellipsoid(f"Guardian ear guard {side}", (side*.43,.267,.23), (.105,.089,.19), brass, head)
    diamond(f"Guardian stone earring {side}", (side*.44,.34,.035), .07,.13,.03, turquoise, head)

loft("Raised nemes crown", [(0,-.52,.72,.31,.18), (0,-.37,.785,.48,.26), (0,-.05,.81,.49,.21),
                           (0,.29,.804,.38,.17), (0,.49,.755,.26,.13)], lapis, head)
for stripe in range(5):
    y = -.44 + stripe * .18
    arc = [(cos(radians(angle)) * (.42 - stripe*.024), y, .72 + sin(radians(angle)) * (.33 - stripe*.022))
           for angle in range(6,179,28)]
    tube(f"Diadem top band {stripe+1}", arc, .033, gold if stripe % 2 == 0 else turquoise, head)
tube("Brow tiara", [(-.33,.495,.62),(-.15,.614,.67),(0,.64,.668),(.15,.614,.67),(.33,.495,.62)], .063, gold, head)
diamond("Forehead jewel setting", (0,.62,.755), .155,.195,.08, brass, head)
diamond("Forehead turquoise star", (0,.71,.76), .102,.145,.07, gem, head)
ellipsoid("Solar disk frame", (0,.53,1.064), (.243,.093,.246), gold, head, 24, 12)
ellipsoid("Carnelian sun disk", (0,.606,1.072), (.173,.067,.166), sunstone, head, 20, 12)
for side in (-1,1):
    crescent = [(0,.50,.843),(side*.185,.52,.873),(side*.286,.49,.997),
                (side*.301,.46,1.161),(side*.250,.425,1.286)]
    tip = tube(f"Solar disk horn {side}", crescent, .064, gold, head)
    for index, point in enumerate(tip.data.splines[0].bezier_points):
        point.radius = (1.0,1.10,1.12,.79,.08)[index]


def leg_rig(side, front):
    name = ("Front" if front else "Hind") + (" right" if side > 0 else " left")
    joint = empty(name, (side*(.56 if front else .53), .98 if front else -1.25, 1.31 if front else 1.25), body)
    ellipsoid(f"{name} stone muscle", (side*.13, 0, -.23), (.38,.48,.57) if front else (.43,.53,.51),
              sand, joint)
    if front:
        ellipsoid(f"{name} gilded pauldron", (side*.31,.025,-.08), (.23,.41,.43), basalt, joint)
        tube(f"{name} shoulder rim", [(side*.47,-.33,-.21),(side*.50,-.21,.15),
                                     (side*.51,.05,.29),(side*.50,.33,.025),(side*.47,.27,-.26)], .041, gold, joint)
        pectoral = [(side*.52,-.25,-.08),(side*.57,0,.17),(side*.53,.29,-.12),
                    (side*.56,.11,-.31),(side*.57,-.12,-.28)]
        plate(f"{name} pauldron cap", pectoral, (-side*.049,0,0), lapis, joint, .037)
        ellipsoid(f"{name} pauldron gem", (side*.566,.048,-.075), (.055,.088,.108), gem, joint, 16, 10)
        for index in range(3):
            y = -.235+.206*index
            tube(f"{name} sun-ray inlay {index+1}", [(side*.552,y,-.082),(side*.56,y*.79,.018),
                                                    (side*.568,y*.58,.070)], .021, gold, joint)
    else:
        tube(f"{name} carved knee", [(side*.44,-.30,-.29),(side*.46,-.055,-.50),
                                   (side*.38,.31,-.36)], .060, brass, joint)
    shift = .22 if front else -.28
    ankle = empty(f"{name} ankle", (side*.14,shift,-.63), joint)
    ellipsoid(f"{name} limestone ankle", (0,.04,-.23), (.225,.287,.41), sand, ankle)
    ellipsoid(f"{name} decorated cuff", (0,.065,-.385), (.253,.287,.157), basalt, ankle)
    for i, (z, mat) in enumerate([(-.29,gold),(-.38,turquoise),(-.47,gold)]):
        vertices = [(.25 * cos(radians(theta)), .067 + .29 * sin(radians(theta)), z)
                    for theta in range(0, 361, 40)]
        tube(f"{name} anklet band {i+1}", vertices, .027, mat, ankle)
    toe_y = .18 if front else .19
    ellipsoid(f"{name} stone paw", (0,toe_y,-.54), (.315,.39,.179), sand, ankle)
    for index in range(3):
        x = (index - 1) * .193
        y = toe_y + .194 + (.042 if index == 1 else .0)
        ellipsoid(f"{name} digit {index+1}", (x,y,-.565), (.111,.191,.116), sand, ankle, 14, 9)
        loft(f"{name} claw {index+1}", [(x,y+.084,-.54,.056,.064),(x,y+.174,-.568,.061,.068),
                                        (x,y+.293,-.633,.010,.020)], ivory, ankle, 10)
    return joint, ankle


legs = {(front, side): leg_rig(side, front) for front in (True, False) for side in (-1, 1)}

tail = empty("Sphinx | segmented tail", (0,-1.66,1.36), body)
tail_points = [(0,0,0),(0,-.37,-.05),(.046,-.73,.10),(.13,-1.03,.45),(.29,-1.08,.78),(.35,-.93,1.07),
               (.32,-.67,1.28),(.26,-.44,1.23)]
tube("Jointed carved lion tail", tail_points, .104, basalt, tail)
for idx, at in enumerate(tail_points[1:-1]):
    ellipsoid(f"Tail gilded segment {idx+1}", at, (.122,.117,.125), brass if idx%2 else gold, tail, 14, 8)
ellipsoid("Tail scarab setting", tail_points[-1], (.202,.27,.133), gold, tail, 18, 9)
ellipsoid("Tail scarab stone", (tail_points[-1][0],tail_points[-1][1],tail_points[-1][2]+.073), (.145,.18,.12), gem,
          tail, 16, 8)

swipe = empty("Sphinx | claw swipe effect", (0, .22, 0), body)
for band in range(3):
    radius = 1.85 + .15*band
    vertices = [(sin(radians(theta))*radius, .47 + cos(radians(theta))*radius, .50 + .10*band + .22*theta/145)
                for theta in range(-68, 78, 12)]
    obj = tube(f"Sunlit rake {band+1}", vertices, .034 if band == 1 else .027, lightglass if band == 1 else gold, swipe)
    for index, point in enumerate(obj.data.splines[0].bezier_points):
        point.radius = max(.15, sin(pi * index / (len(vertices)-1)))

shockwave = empty("Sphinx | stone slam effect", (0, .9, .06), body)
for arc_index in range(9):
    start = arc_index*40
    arc = [(sin(radians(theta)) * 1.9, cos(radians(theta)) * 1.9, .035 + .02 * sin(pi*(theta-start)/29))
           for theta in range(start,start+29,4)]
    obj = tube(f"Shattered energy ring {arc_index+1}", arc, .036, lightglass if arc_index%2 else gold, shockwave)
    for index, point in enumerate(obj.data.splines[0].bezier_points):
        point.radius = max(.20, sin(pi * index / (len(arc)-1)))
    x,y,z = arc[2]
    diamond(f"Erupting shard {arc_index+1}", (x,y,z+.19+arc_index%3*.09), .066, .14, .037,
            turquoise if arc_index%3 else gold, shockwave)


def visible(group, show):
    for child in group.children:
        child.hide_render = not show


def clear_pose():
    body.rotation_euler = (0,0,0)
    body.location = (0,0,0)
    body.scale = (1,1,1)
    head.rotation_euler = (0,0,0)
    head.location = (0,1.48,2.06)
    jaw.rotation_euler = (0,0,0)
    tail.rotation_euler = (0,0,0)
    for joint, ankle in legs.values():
        joint.rotation_euler = (0,0,0)
        ankle.rotation_euler = (0,0,0)
    visible(swipe, False)
    visible(shockwave, False)


def pose(clip, index):
    clear_pose()
    phase = index * 2*pi / FRAMES[clip]
    if clip in ("Idle", "Idle_Combat"):
        engaged = clip == "Idle_Combat"
        body.scale.z = 1 + .015*sin(phase) - (.053 if engaged else 0)
        body.rotation_euler.x = -.035 if engaged else 0
        head.rotation_euler.x = .045*cos(phase) + (.145 if engaged else 0)
        head.rotation_euler.z = (.029 if engaged else .052)*sin(phase)
        tail.rotation_euler.z = (.29 if engaged else .18)*sin(phase+.80)
        tail.rotation_euler.x = .065*sin(phase)
        if engaged:
            jaw.rotation_euler.x = -.12 - .035*sin(phase)
            for side in (-1, 1):
                legs[(True,side)][0].rotation_euler.x = .09
                legs[(False,side)][0].rotation_euler.x = -.11
    if clip == "Walk":
        body.location.z = .028 - .053*cos(2*phase)
        body.rotation_euler.y = .059*cos(phase)
        body.rotation_euler.z = .04*sin(phase)
        head.rotation_euler.x = -.053*cos(2*phase)
        tail.rotation_euler.z = .25*sin(phase-1.1)
        for (front, side),(joint, ankle) in legs.items():
            side_phase = phase + (pi if (side > 0) == front else 0)
            joint.rotation_euler.x = .39*sin(side_phase)
            ankle.rotation_euler.x = -max(0, .43*cos(side_phase))
    if clip == "Attack_01":
        reach = [0, -.14, -.36, -.52, .92, .81, .48, .22, 0][index]
        paw, wrist = legs[(True, 1)]
        paw.rotation_euler.x = .99 * reach
        paw.rotation_euler.y = .48 * abs(reach)
        paw.rotation_euler.z = -.28 * reach
        wrist.rotation_euler.x = -.18 * abs(reach)
        body.rotation_euler.z = -.22*reach
        body.rotation_euler.y = -.16*reach
        body.location = (-.12*reach, .33*max(0,reach), .18*abs(reach))
        tail.rotation_euler.z = .30 * reach
        head.rotation_euler.z = -.26*reach
        head.rotation_euler.x = -abs(reach)*.12
        jaw.rotation_euler.x = -.29*max(0,reach)
        visible(swipe, index in (4,5))
        swipe.rotation_euler.z = .20 if index == 4 else -.27
    if clip == "Attack_02":
        rise = [0,.28,.60,.91,1,.00,-.20,-.10,0][index]
        body.location.z = .43*rise
        body.location.y = .11 if index in (5,6) else 0
        body.rotation_euler.x = .25*rise
        tail.rotation_euler.x = -.36*rise
        head.rotation_euler.x = -.48*rise + (.30 if index == 5 else 0)
        jaw.rotation_euler.x = -.40*max(0,rise)
        for side in (-1,1):
            front, wrist = legs[(True,side)]
            front.rotation_euler.x = .77*rise
            front.rotation_euler.y = .22*side*rise
            wrist.rotation_euler.x = -.48*rise
            legs[(False,side)][0].rotation_euler.x = -.13*rise
        visible(shockwave, index in (5,6,7))
        shockwave.scale = [1,1,1] if index == 5 else [1.24,1.24,.53] if index == 6 else [1.38,1.38,.18]
    if clip == "Hurt":
        reaction = [0,.83,1,.45,0][index]
        body.location.y = -.24*reaction
        body.rotation_euler.x = .15*reaction
        body.rotation_euler.y = .19*reaction
        head.rotation_euler.x = .27*reaction
        head.rotation_euler.z = .29*reaction
        jaw.rotation_euler.x = -.23*reaction
        tail.rotation_euler.x = -.31*reaction
        legs[(True,-1)][0].rotation_euler.x = -.26*reaction
    if clip == "Death":
        fall = [0,.07,.19,.39,.60,.77,.89,.97,1,1][index]
        body.location = (.44*fall,-.18*fall,-.52*fall)
        body.scale = (1-.09*fall,1-.09*fall,1-.05*fall)
        body.rotation_euler.y = -.93*fall
        body.rotation_euler.x = -.15*fall
        head.location.z -= .29*fall
        head.rotation_euler.x = -.29*fall
        head.rotation_euler.y = -.29*fall
        jaw.rotation_euler.x = -.36*fall
        tail.rotation_euler.x = .72*fall
        tail.rotation_euler.z = -.70*fall
        for (front, side),(joint, ankle) in legs.items():
            joint.rotation_euler.x = (.56 if front else -.47)*fall
            joint.rotation_euler.y = (.39 if side > 0 else .35)*fall
            ankle.rotation_euler.x = (-.37 if front else .66)*fall


def aim(obj, at):
    obj.rotation_euler = (Vector(at) - obj.location).to_track_quat("-Z", "Y").to_euler()


def area(name, at, energy, color, size):
    data = bpy.data.lights.new(name, "AREA")
    data.energy = energy
    data.color = color
    data.shape = "DISK"
    data.size = size
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    obj.location = at
    aim(obj, (0, 0, 1.5))
    return obj


scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE"
scene.eevee.taa_render_samples = 12
scene.render.resolution_x = scene.render.resolution_y = SIZE
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.render.image_settings.compression = 24
scene.render.film_transparent = True
scene.world.color = (.12,.12,.12)
scene.view_settings.view_transform = "AgX"
scene.view_settings.look = "AgX - High Contrast"

camera_data = bpy.data.cameras.new("Orthographic sprite camera")
camera_data.type = "ORTHO"
camera_data.ortho_scale = ORTHO_SCALE
camera = bpy.data.objects.new("Orthographic sprite camera", camera_data)
bpy.context.collection.objects.link(camera)
scene.camera = camera
key = area("Warm temple key", (-3,4,8), 1290, (1,.79,.56), 4.1)
fill = area("Blue skylight", (4,-2,6), 420, (.53,.70,1), 5.7)
rim = area("Golden rim", (1,3,6), 1050, (1,.79,.53), 2.65)
focus = Vector((0, 0, (0.5 - PIVOT_Y) * ORTHO_SCALE / cos(ELEVATION)))


def set_direction(sector):
    angle = (2*pi / 8)*sector
    camera.location = focus + Vector((sin(angle)*cos(ELEVATION), -cos(angle)*cos(ELEVATION), sin(ELEVATION))) * 9
    aim(camera, focus)
    # Stable sprite lighting follows the viewer so all eight silhouettes remain readable.
    follow_angle = angle + pi / 7
    key.location = (5.0*sin(follow_angle), -5.0*cos(follow_angle), 7.0)
    fill.location = (4.0*sin(angle-1.15), -4.0*cos(angle-1.15), 5.6)
    rim.location = (-4.8*sin(angle+.1), 4.8*cos(angle+.1), 7.2)
    for lamp in (key, fill, rim):
        aim(lamp, (0,0,1.5))


def render(clips, overwrite=False):
    for clip, indices in clips:
        outdir = OUTPUT / clip
        outdir.mkdir(parents=True, exist_ok=True)
        for direction in range(8):
            set_direction(direction)
            for index in indices:
                destination = outdir / f"{direction}_{index:02d}.png"
                if destination.exists() and not overwrite:
                    continue
                pose(clip,index)
                scene.render.filepath = str(destination)
                bpy.ops.render.render(write_still=True)


args = sys.argv[sys.argv.index("--")+1:] if "--" in sys.argv else []
if "--preview" in args:
    render([("Idle",[0]), ("Attack_01",[4]), ("Attack_02",[5]), ("Death",[9])])
elif "--export-blend" in args:
    clear_pose()
    set_direction(3)
    bpy.ops.wm.save_as_mainfile(filepath=str(OUTPUT / "Sphinx Guardian.blend"))
else:
    requested = [arg for arg in args if not arg.startswith("--")]
    filtered = [(clip, range(frames)) for clip, frames in FRAMES.items() if not requested or clip in requested]
    render(filtered, "--overwrite" in args)
