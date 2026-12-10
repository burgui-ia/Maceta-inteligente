import bpy
import bmesh
import math
import os

# ==============================================================================
# SCRIPT BLENDER 3D: LOGO "MACETA INTELIGENTE" (v4 - con color)
# - Botella (izquierda) y Compostador (derecha) acostados en el plano XY.
# - Maceta más grande y postes separados para que no choquen con las plantas.
# - Texto "MACETA INTELIGENTE" más grande y contenido dentro del aro circular.
# - v4: paleta de colores del proyecto (verde bosque, dorado, botones LED),
#   exporta el logo a Unity (FBX) y renderiza la imagen marcador para la RA.
#
# Uso desde terminal (sin abrir Blender):
#   blender --background --factory-startup --python logo_maceta_inteligente.py
# ==============================================================================

CARPETA = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else os.getcwd()
PROYECTO = os.path.dirname(CARPETA)
RUTA_FBX = os.path.join(PROYECTO, "Assets", "AR", "Modelos", "LogoMacetaInteligente.fbx")
RUTA_MARCADOR = os.path.join(PROYECTO, "Assets", "AR", "MarcadorLogo.png")
RUTA_BLEND = os.path.join(CARPETA, "logo_maceta_inteligente.blend")

# ── Paleta (mismos colores que la app y la presentación) ──
PALETA = {
    "base":      {"color": "#14261B", "metal": 0.0, "rough": 0.55},           # verde bosque
    "aro":       {"color": "#E9B92F", "metal": 0.9, "rough": 0.25},           # dorado sol
    "maceta":    {"color": "#2C3A48", "metal": 0.25, "rough": 0.45},          # carcasa
    "btn_luz":   {"color": "#F2C230", "metal": 0.0, "rough": 0.2, "emision": 1.5},
    "btn_agua":  {"color": "#38B6F2", "metal": 0.0, "rough": 0.2, "emision": 1.5},
    "btn_npk":   {"color": "#4ADE80", "metal": 0.0, "rough": 0.2, "emision": 1.5},
    "botella":   {"color": "#2F8FE0", "metal": 0.05, "rough": 0.1},           # agua
    "compost":   {"color": "#14B886", "metal": 0.05, "rough": 0.3},           # tanque NPK
    "plantas":   {"color": "#5DBB63", "metal": 0.0, "rough": 0.6},
    "led":       {"color": "#F4D35E", "metal": 0.0, "rough": 0.3, "emision": 3.0},
    "panel":     {"color": "#22355E", "metal": 0.7, "rough": 0.15},           # panel solar
    "texto":     {"color": "#F6F4EC", "metal": 0.0, "rough": 0.4},            # crema
}


def hex_a_lineal(h):
    h = h.lstrip("#")
    srgb = [int(h[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]
    return tuple(c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in srgb)


def material(nombre):
    clave = "MI_" + nombre
    if clave in bpy.data.materials:
        return bpy.data.materials[clave]
    p = PALETA[nombre]
    rgb = hex_a_lineal(p["color"])
    mat = bpy.data.materials.new(clave)
    mat.diffuse_color = (*rgb, 1.0)          # color en el viewport y en el render Workbench
    mat.metallic = p["metal"]
    mat.roughness = p["rough"]
    try:
        mat.use_nodes = True
    except Exception:
        pass
    bsdf = mat.node_tree.nodes.get("Principled BSDF") if mat.node_tree else None
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*rgb, 1.0)
        bsdf.inputs["Metallic"].default_value = p["metal"]
        bsdf.inputs["Roughness"].default_value = p["rough"]
        if p.get("emision"):
            bsdf.inputs["Emission Color"].default_value = (*rgb, 1.0)
            bsdf.inputs["Emission Strength"].default_value = p["emision"]
    return mat


def pintar(obj, nombre):
    if obj and obj.data and hasattr(obj.data, "materials"):
        obj.data.materials.clear()
        obj.data.materials.append(material(nombre))


def clear_previous():
    col_name = "Logo_3D_Maceta_Inteligente"
    if col_name in bpy.data.collections:
        col = bpy.data.collections[col_name]
        for obj in list(col.objects):
            m = obj.data
            bpy.data.objects.remove(obj, do_unlink=True)
            if m and m.users == 0 and isinstance(m, bpy.types.Mesh):
                bpy.data.meshes.remove(m)
        bpy.data.collections.remove(col)


def move_to_col(obj, col):
    for c in list(obj.users_collection):
        c.objects.unlink(obj)
    col.objects.link(obj)
    if obj.data and hasattr(obj.data, "materials"):
        obj.data.materials.clear()


def join_mesh_list(obj_list, new_name, col):
    if not obj_list:
        return None
    bpy.ops.object.select_all(action='DESELECT')
    for o in obj_list:
        o.select_set(True)
    bpy.context.view_layer.objects.active = obj_list[0]
    bpy.ops.object.join()
    joined = bpy.context.active_object
    joined.name = new_name
    move_to_col(joined, col)
    return joined


def create_flat_profile_y(name, profile_ry, segments=16, z_flatten=0.42, location=(0.0, 0.0, 0.0)):
    """
    Construye un objeto de revolución ACOSTADO a lo largo del eje +Y (igual que la maceta)
    y ligeramente aplanado en Z para dar efecto de relieve 2.5D sobre el medallón.
    """
    bm = bmesh.new()
    rings = []
    for r, y_pos in profile_ry:
        ring = []
        for s in range(segments):
            ang = s * (2.0 * math.pi / segments)
            x = r * math.cos(ang)
            z = r * math.sin(ang) * z_flatten
            ring.append(bm.verts.new((x, y_pos, z)))
        rings.append(ring)

    bm.faces.new(rings[0])
    bm.faces.new(list(reversed(rings[-1])))

    for i in range(len(rings) - 1):
        for s in range(segments):
            ns = (s + 1) % segments
            bm.faces.new((rings[i][s], rings[i + 1][s], rings[i + 1][ns], rings[i][ns]))

    bm.normal_update()
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()

    obj = bpy.data.objects.new(name, mesh)
    obj.location = location
    bpy.context.collection.objects.link(obj)
    return obj


def build_3d_logo():
    clear_previous()
    col = bpy.data.collections.new("Logo_3D_Maceta_Inteligente")
    bpy.context.scene.collection.children.link(col)

    root_empty = bpy.data.objects.new("Logo_3D_Maceta_ROOT", None)
    root_empty.location = (0.0, 0.0, 0.0)
    root_empty.empty_display_type = 'PLAIN_AXES'
    col.objects.link(root_empty)

    def parent_to_root(obj):
        obj.parent = root_empty
        obj.matrix_parent_inverse = root_empty.matrix_world.inverted()

    # 01. PLACA BASE DEL MEDALLÓN Y ARO EXTERIOR
    bpy.ops.mesh.primitive_cylinder_add(vertices=48, radius=1.05, depth=0.06, location=(0.0, 0.0, 0.03))
    obj_disc = bpy.context.active_object
    obj_disc.name = "01_Logo_Base_Medallon"
    move_to_col(obj_disc, col)
    parent_to_root(obj_disc)
    pintar(obj_disc, "base")

    bpy.ops.mesh.primitive_torus_add(
        major_segments=48, minor_segments=12,
        major_radius=1.04, minor_radius=0.035,
        location=(0.0, 0.0, 0.055)
    )
    obj_ring = bpy.context.active_object
    obj_ring.name = "02_Logo_Aro_Exterior"
    move_to_col(obj_ring, col)
    parent_to_root(obj_ring)
    pintar(obj_ring, "aro")

    # 02. ISOTIPO CENTRAL: MACETA MÁS GRANDE Y POSTES ABIERTOS
    pot_parts = []
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, -0.02, 0.09))
    pot_body = bpy.context.active_object
    pot_body.scale = (0.88, 0.36, 0.055)
    bpy.ops.object.transform_apply(scale=True)
    pot_parts.append(pot_body)

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, -0.02, 0.125))
    console_frame = bpy.context.active_object
    console_frame.scale = (0.48, 0.16, 0.022)
    bpy.ops.object.transform_apply(scale=True)
    pot_parts.append(console_frame)

    for sx in (-0.39, 0.39):
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=(sx, 0.36, 0.085))
        post = bpy.context.active_object
        post.scale = (0.042, 0.42, 0.042)
        bpy.ops.object.transform_apply(scale=True)
        pot_parts.append(post)

    obj_pot_logo = join_mesh_list(pot_parts, "03_Logo_Isotipo_Maceta", col)
    parent_to_root(obj_pot_logo)
    pintar(obj_pot_logo, "maceta")

    # 3 Botones circulares (Luz, Agua, NPK)
    for bname, bx, mat in [("Btn_Luz", -0.14, "btn_luz"), ("Btn_Agua", 0.00, "btn_agua"), ("Btn_NPK", 0.14, "btn_npk")]:
        bpy.ops.mesh.primitive_cylinder_add(vertices=16, radius=0.042, depth=0.03, location=(bx, -0.02, 0.142))
        btn = bpy.context.active_object
        btn.name = f"04_{bname}"
        move_to_col(btn, col)
        parent_to_root(btn)
        pintar(btn, mat)

    # 03. BOTELLA DE AGUA ACOSTADA EN RELIEVE (Izquierda)
    bottle_profile = [
        (0.055, 0.00), (0.082, 0.03), (0.082, 0.14), (0.068, 0.19), (0.082, 0.24),
        (0.075, 0.29), (0.032, 0.34), (0.032, 0.37), (0.042, 0.38), (0.038, 0.41),
    ]
    obj_bottle = create_flat_profile_y("05A_Logo_Botella_Agua", bottle_profile,
                                       segments=16, z_flatten=0.45, location=(-0.60, -0.20, 0.085))
    move_to_col(obj_bottle, col)
    parent_to_root(obj_bottle)
    pintar(obj_bottle, "botella")

    # 04. CILINDRO COMPOSTADOR / NPK ACOSTADO EN RELIEVE (Derecha)
    composter_profile = [
        (0.065, 0.00), (0.085, 0.02), (0.085, 0.28), (0.092, 0.29),
        (0.092, 0.32), (0.075, 0.35), (0.040, 0.37),
    ]
    obj_composter = create_flat_profile_y("05B_Logo_Tanque_Compostador", composter_profile,
                                          segments=16, z_flatten=0.45, location=(0.60, -0.20, 0.085))
    move_to_col(obj_composter, col)
    parent_to_root(obj_composter)
    pintar(obj_composter, "compost")

    # 05. 3 PLANTAS 3D CENTRADAS
    plant_parts = []
    for px in (-0.21, 0.0, 0.21):
        for ang_deg in (55, 78, 102, 125):
            rad = math.radians(ang_deg)
            lx = px + math.cos(rad) * 0.085
            ly = 0.16 + math.sin(rad) * 0.105
            bpy.ops.mesh.primitive_cylinder_add(
                vertices=6, radius=0.030, depth=0.042,
                location=(lx, ly, 0.092),
                rotation=(0.0, 0.0, rad - math.pi / 2.0)
            )
            leaf = bpy.context.active_object
            leaf.scale = (0.75, 1.65, 1.0)
            bpy.ops.object.transform_apply(scale=True)
            plant_parts.append(leaf)

    obj_plants = join_mesh_list(plant_parts, "06_Logo_Plantas_3D", col)
    parent_to_root(obj_plants)
    pintar(obj_plants, "plantas")

    # 06. BARRA LED Y PANEL SOLAR SUPERIOR
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.58, 0.098))
    obj_led = bpy.context.active_object
    obj_led.name = "07A_Logo_Barra_Luz_UV"
    obj_led.scale = (0.84, 0.048, 0.045)
    bpy.ops.object.transform_apply(scale=True)
    move_to_col(obj_led, col)
    parent_to_root(obj_led)
    pintar(obj_led, "led")

    bpy.ops.mesh.primitive_cube_add(size=1.0, location=(0.0, 0.67, 0.102))
    obj_solar = bpy.context.active_object
    obj_solar.name = "07B_Logo_Panel_Solar"
    obj_solar.scale = (0.94, 0.10, 0.052)
    bpy.ops.object.transform_apply(scale=True)
    move_to_col(obj_solar, col)
    parent_to_root(obj_solar)
    pintar(obj_solar, "panel")

    # 07. TEXTO 3D
    text_objs = []
    lines_spec = [
        ("MACETA", -0.42, 0.175),
        ("INTELIGENTE", -0.64, 0.145),
    ]
    for txt_str, y_pos, sz in lines_spec:
        bpy.ops.object.text_add(location=(0.0, y_pos, 0.058))
        t_obj = bpy.context.active_object
        t_obj.data.body = txt_str
        t_obj.data.align_x = 'CENTER'
        t_obj.data.align_y = 'CENTER'
        t_obj.data.size = sz
        t_obj.data.extrude = 0.032
        t_obj.data.bevel_depth = 0.005
        t_obj.data.bevel_resolution = 2
        bpy.ops.object.convert(target='MESH')
        text_objs.append(bpy.context.active_object)

    obj_text_3d = join_mesh_list(text_objs, "08_Logo_Texto_3D", col)
    parent_to_root(obj_text_3d)
    pintar(obj_text_3d, "texto")

    print("¡Logo 3D v4 generado con colores!")
    return root_empty


def exportar_fbx(ruta):
    os.makedirs(os.path.dirname(ruta), exist_ok=True)
    bpy.ops.object.select_all(action='DESELECT')
    bpy.ops.export_scene.fbx(
        filepath=ruta,
        use_selection=False,
        object_types={'EMPTY', 'MESH'},
        apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y',
        use_mesh_modifiers=True,
        mesh_smooth_type='FACE',
        path_mode='AUTO',
    )
    print("FBX exportado:", ruta)


def renderizar_marcador(ruta, resolucion=1024):
    """Vista cenital del logo a color sobre fondo blanco: es la imagen que se imprime y se escanea."""
    os.makedirs(os.path.dirname(ruta), exist_ok=True)
    escena = bpy.context.scene

    cam_data = bpy.data.cameras.new("Cam_Marcador")
    cam_data.type = 'ORTHO'
    cam_data.ortho_scale = 2.3
    cam = bpy.data.objects.new("Cam_Marcador", cam_data)
    cam.location = (0.0, 0.0, 5.0)
    escena.collection.objects.link(cam)
    escena.camera = cam

    escena.render.engine = 'BLENDER_WORKBENCH'
    escena.display.shading.light = 'STUDIO'
    escena.display.shading.color_type = 'MATERIAL'
    escena.display.shading.show_cavity = True
    escena.display.shading.cavity_type = 'BOTH'
    escena.display.shading.show_shadows = True
    escena.render.film_transparent = False
    if escena.world is None:
        escena.world = bpy.data.worlds.new("Mundo")
    escena.world.color = (1.0, 1.0, 1.0)
    escena.view_settings.view_transform = 'Standard'
    escena.render.resolution_x = resolucion
    escena.render.resolution_y = resolucion
    escena.render.resolution_percentage = 100
    escena.render.image_settings.file_format = 'PNG'
    escena.render.filepath = ruta
    bpy.ops.render.render(write_still=True)

    bpy.data.objects.remove(cam, do_unlink=True)
    print("Marcador renderizado:", ruta)


if __name__ == "__main__":
    # Escena limpia (sin el cubo, cámara y luz por defecto)
    for o in list(bpy.data.objects):
        if o.name in ("Cube", "Camera", "Light"):
            bpy.data.objects.remove(o, do_unlink=True)

    build_3d_logo()

    if bpy.app.background:
        exportar_fbx(RUTA_FBX)
        renderizar_marcador(RUTA_MARCADOR)
        bpy.ops.wm.save_as_mainfile(filepath=RUTA_BLEND)
        print("Guardado:", RUTA_BLEND)
