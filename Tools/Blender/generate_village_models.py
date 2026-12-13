# cozy-animal-village 로우폴리 모델 생성 스크립트 (Blender 4.2)
# 실행: blender -b --factory-startup -P generate_village_models.py -- <출력 폴더>
# 머티리얼은 이름만 정의하고, Unity 임포트 시 같은 이름의 머티리얼(04_Art/Materials)로 리맵합니다.
import bpy, bmesh, math, random, os, sys

OUT = sys.argv[sys.argv.index("--") + 1]

# Blender 뷰포트 미리보기용 색 (실제 게임 색은 Unity 머티리얼이 결정)
PALETTE = {
    "M_Player": (0.45, 0.72, 0.95), "M_NPC_Baekdanggeun": (0.85, 0.42, 0.18), "M_NPC_TestCat": (0.98, 0.86, 0.45),
    "M_Skin": (1.0, 0.85, 0.72), "M_Hair": (0.45, 0.28, 0.18), "M_Pants": (0.35, 0.38, 0.55),
    "M_Black": (0.12, 0.1, 0.1), "M_White": (0.97, 0.95, 0.9), "M_Pink": (0.95, 0.6, 0.65),
    "M_FurDark": (0.35, 0.18, 0.12), "M_CatStripe": (0.9, 0.62, 0.3),
    "M_Wood": (0.62, 0.43, 0.28), "M_WoodDark": (0.45, 0.3, 0.2),
    "M_Leaf": (0.45, 0.72, 0.4), "M_LeafLight": (0.62, 0.82, 0.45), "M_Rock": (0.62, 0.62, 0.66),
    "M_Cardboard": (0.8, 0.63, 0.42), "M_Tape": (0.9, 0.85, 0.7), "M_Fabric": (0.95, 0.7, 0.55),
    "M_Awning": (0.92, 0.45, 0.42), "M_Apple": (0.9, 0.25, 0.25),
}


def mat(name):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.diffuse_color = (*PALETTE[name], 1)
    return m


def part(kind, mat_name, pos=(0, 0, 0), size=(1, 1, 1), rot=(0, 0, 0), seg=8, top=0.5, sub=1, jitter=0.0):
    """pos/size는 Unity 기준(x 오른쪽, y 위, z 정면)으로 받고 Blender 좌표로 변환합니다.
    FBX(-Z Forward, Y Up) 내보내기 후 Unity가 X를 반전하므로 Blender = (-x, -z, y)."""
    bm = bmesh.new()
    if kind == "cube":
        bmesh.ops.create_cube(bm, size=1.0)
    elif kind == "ico":
        bmesh.ops.create_icosphere(bm, subdivisions=sub, radius=0.5)
    elif kind == "sphere":
        bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.5)
    elif kind in ("cyl", "cone"):
        bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=0.5,
                              radius2=0.0 if kind == "cone" else top, depth=1.0)
    if jitter:
        for v in bm.verts:
            v.co += v.co.normalized() * random.uniform(-jitter, jitter)
    me = bpy.data.meshes.new("part")
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new("part", me)
    bpy.context.collection.objects.link(ob)
    me.materials.append(mat(mat_name))
    x, y, z = pos
    sx, sy, sz = size
    ob.location = (-x, -z, y)
    ob.scale = (sx, sz, sy)
    ob.rotation_euler = [math.radians(a) for a in rot]
    return ob


def export(name, parts):
    bpy.ops.object.select_all(action="DESELECT")
    for p in parts:
        p.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)  # 피벗 = 월드 원점
    ob.name = ob.data.name = name
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(OUT, name + ".fbx"), use_selection=True, object_types={"MESH"},
        apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
        mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    bpy.ops.object.delete()


def sym(kind, m, x, y, z, size, **kw):
    """좌우 대칭 파츠 한 쌍"""
    return [part(kind, m, (x, y, z), size, **kw), part(kind, m, (-x, y, z), size, **kw)]


# ---------- 캐릭터 (피벗 = 캡슐 콜라이더 중심, 발바닥 y = -1) ----------
def player():
    p = []
    p += sym("cyl", "M_Pants", 0.11, -0.825, 0, (0.18, 0.35, 0.18))
    p += sym("cube", "M_WoodDark", 0.11, -0.95, 0.03, (0.2, 0.1, 0.26))
    p.append(part("cyl", "M_Player", (0, -0.4, 0), (0.55, 0.5, 0.45), top=0.42))
    p += sym("cyl", "M_Player", 0.33, -0.38, 0, (0.14, 0.4, 0.14))
    p += sym("sphere", "M_Skin", 0.33, -0.6, 0, (0.14, 0.14, 0.14))
    p.append(part("sphere", "M_Skin", (0, 0.2, 0), (0.75, 0.7, 0.7)))
    p.append(part("sphere", "M_Hair", (0, 0.36, -0.06), (0.8, 0.5, 0.72)))
    p += sym("sphere", "M_Black", 0.13, 0.17, 0.33, (0.08, 0.12, 0.04))
    p += sym("sphere", "M_Pink", 0.22, 0.08, 0.3, (0.1, 0.05, 0.03))
    return p


def red_panda():
    fur, dark = "M_NPC_Baekdanggeun", "M_FurDark"
    p = []
    p += sym("cyl", dark, 0.13, -0.85, 0, (0.2, 0.3, 0.2))
    p.append(part("sphere", fur, (0, -0.45, 0), (0.62, 0.62, 0.55)))
    p.append(part("sphere", dark, (0, -0.47, 0.18), (0.4, 0.42, 0.22)))
    p += sym("cyl", dark, 0.3, -0.42, 0.02, (0.14, 0.35, 0.14))
    p.append(part("sphere", fur, (0, 0.12, 0), (0.78, 0.66, 0.66)))
    p.append(part("sphere", "M_White", (0, 0.02, 0.26), (0.34, 0.22, 0.2)))
    p += sym("sphere", "M_White", 0.16, 0.25, 0.27, (0.14, 0.1, 0.06))
    p += sym("sphere", "M_Black", 0.14, 0.14, 0.31, (0.07, 0.09, 0.04))
    p.append(part("sphere", "M_Black", (0, 0.07, 0.36), (0.08, 0.05, 0.05)))
    p += sym("cone", fur, 0.27, 0.5, -0.02, (0.22, 0.22, 0.12), seg=6)
    p += sym("cone", "M_White", 0.27, 0.48, 0.02, (0.13, 0.14, 0.06), seg=6)
    # 줄무늬 꼬리: 몸 뒤에서 위로 말려 올라감
    tail = [(-0.75, -0.38), (-0.62, -0.5), (-0.47, -0.58), (-0.31, -0.62), (-0.15, -0.6)]
    for i, (y, z) in enumerate(tail):
        p.append(part("ico", dark if i % 2 else fur, (0, y, z), (0.28, 0.24, 0.28)))
    return p


def cat():
    fur = "M_NPC_TestCat"
    p = []
    p += sym("cyl", fur, 0.13, -0.85, 0, (0.2, 0.3, 0.2))
    p += sym("sphere", "M_White", 0.13, -0.97, 0.06, (0.2, 0.08, 0.22))
    p.append(part("sphere", fur, (0, -0.45, 0), (0.6, 0.6, 0.52)))
    p.append(part("sphere", "M_White", (0, -0.47, 0.17), (0.38, 0.4, 0.2)))
    p += sym("cyl", fur, 0.29, -0.42, 0.02, (0.14, 0.35, 0.14))
    p.append(part("sphere", fur, (0, 0.12, 0), (0.8, 0.66, 0.66)))
    p += sym("cone", fur, 0.24, 0.5, 0, (0.24, 0.26, 0.16), seg=4)
    p += sym("cone", "M_Pink", 0.24, 0.47, 0.04, (0.13, 0.15, 0.06), seg=4)
    for x in (-0.1, 0, 0.1):
        p.append(part("cube", "M_CatStripe", (x, 0.38, 0.22), (0.05, 0.12, 0.06)))
    p.append(part("sphere", "M_White", (0, 0.03, 0.27), (0.3, 0.18, 0.15)))
    p.append(part("sphere", "M_Pink", (0, 0.08, 0.34), (0.07, 0.05, 0.04)))
    p += sym("sphere", "M_Black", 0.15, 0.15, 0.31, (0.07, 0.1, 0.04))
    tail = [(-0.8, -0.32), (-0.72, -0.45), (-0.6, -0.55), (-0.45, -0.6), (-0.3, -0.6)]
    for i, (y, z) in enumerate(tail):
        p.append(part("ico", "M_CatStripe" if i == 4 else fur, (0, y, z), (0.16, 0.16, 0.16)))
    return p


# ---------- 환경 (피벗 = 바닥 중심) ----------
def tree():
    return [
        part("cyl", "M_Wood", (0, 0.55, 0), (0.3, 1.1, 0.3), seg=6, top=0.35),
        part("ico", "M_Leaf", (0, 1.5, 0), (1.4, 1.1, 1.4)),
        part("ico", "M_LeafLight", (0.1, 2.05, 0.05), (1.0, 0.85, 1.0)),
        part("ico", "M_Leaf", (-0.5, 1.6, 0.25), (0.7, 0.6, 0.7)),
    ]


def rock():
    random.seed(7)
    return [
        part("ico", "M_Rock", (0, 0.33, 0), (1.0, 0.75, 0.9), jitter=0.06),
        part("ico", "M_Rock", (0.45, 0.15, 0.25), (0.45, 0.35, 0.4), jitter=0.05),
    ]


def moving_box():
    return [
        part("cube", "M_Cardboard", (0, 0.4, 0), (0.8, 0.8, 0.8)),
        part("cube", "M_Tape", (0, 0.805, 0), (0.14, 0.02, 0.82)),
        part("cube", "M_Tape", (0, 0.7, 0.405), (0.14, 0.2, 0.02)),
        part("cube", "M_Tape", (0, 0.7, -0.405), (0.14, 0.2, 0.02)),
        part("cube", "M_White", (-0.2, 0.42, 0.405), (0.25, 0.15, 0.01)),
    ]


def bed():
    return [
        part("cube", "M_Wood", (0, 0.125, 0), (1.0, 0.25, 2.0)),
        part("cube", "M_WoodDark", (0, 0.4, -0.96), (1.04, 0.8, 0.1)),
        part("cube", "M_WoodDark", (0, 0.22, 0.97), (1.04, 0.44, 0.08)),
        part("cube", "M_White", (0, 0.32, 0), (0.92, 0.15, 1.84)),
        part("cube", "M_Fabric", (0, 0.38, 0.33), (0.96, 0.08, 1.2)),
        part("cube", "M_White", (0, 0.45, -0.68), (0.6, 0.12, 0.35)),
    ]


def shop_stand():
    p = [
        part("cube", "M_Wood", (0, 0.45, 0), (1.5, 0.9, 0.9)),
        part("cube", "M_WoodDark", (0, 0.94, 0), (1.6, 0.08, 1.0)),
    ]
    p += sym("cyl", "M_WoodDark", 0.72, 1.58, -0.42, (0.08, 1.2, 0.08), seg=6)
    p += sym("cyl", "M_WoodDark", 0.72, 1.43, 0.42, (0.08, 0.9, 0.08), seg=6)
    # 줄무늬 차양: 앞쪽(+z)이 낮도록 X축으로 기울임
    for i in range(6):
        x = -0.75 + 0.25 + i * 0.25 - 0.125
        p.append(part("cube", "M_Awning" if i % 2 == 0 else "M_White", (x, 2.06, 0), (0.25, 0.05, 1.2), rot=(17, 0, 0)))
    p.append(part("cube", "M_Wood", (-0.4, 1.04, 0.05), (0.5, 0.12, 0.4)))
    for x, z in ((-0.52, 0.0), (-0.36, 0.12), (-0.3, -0.05)):
        p.append(part("ico", "M_Apple", (x, 1.15, z), (0.14, 0.14, 0.14)))
    p.append(part("cube", "M_Wood", (0.4, 1.04, 0.05), (0.5, 0.12, 0.4)))
    for x, z in ((0.3, 0.05), (0.5, -0.02)):
        p.append(part("ico", "M_LeafLight", (x, 1.18, z), (0.2, 0.18, 0.2)))
    return p


def bridge():
    p = []
    for i in range(9):
        p.append(part("cube", "M_Wood" if i % 2 == 0 else "M_WoodDark", (0, 0.08, -2.2 + i * 0.55), (3.6, 0.1, 0.5)))
    p += sym("cube", "M_WoodDark", 1.5, 0.03, 0, (0.15, 0.06, 5.0))
    for z in (-2.4, -0.8, 0.8, 2.4):
        p += sym("cube", "M_WoodDark", 1.85, 0.4, z, (0.12, 0.8, 0.12))
    p += sym("cube", "M_Wood", 1.85, 0.75, 0, (0.1, 0.08, 5.0))
    return p


bpy.ops.wm.read_factory_settings(use_empty=True)
os.makedirs(OUT, exist_ok=True)
for name, fn in [("SM_Player", player), ("SM_NPC_RedPanda", red_panda), ("SM_NPC_Cat", cat),
                 ("SM_Tree", tree), ("SM_Rock", rock), ("SM_MovingBox", moving_box),
                 ("SM_Bed", bed), ("SM_ShopStand", shop_stand), ("SM_Bridge", bridge)]:
    export(name, fn())
print("DONE", OUT)
