"""Writes assets/shaders/bake.tres: one material for every shader of the game.

usage: python tools/make_bake.py     (from the folder of the project, after a shader was added or taken away)
The shader baker of Godot only bakes shaders that it finds in a material inside a scene or a resource. The game makes all of its materials in the code, where the baker cannot see them,
so without this file the exported game would translate every shader on the PC of the player when it needs it first. Nothing loads the file. With --check it only says what is missing.
"""
import pathlib, re, sys

home = pathlib.Path("assets/shaders"); file = home / "bake.tres"; names = sorted(p.stem for p in home.glob("*.gdshader"))
if "--check" in sys.argv:
    have = set(re.findall(r"shaders/(\w+)\.gdshader", file.read_text(encoding="utf-8"))) if file.exists() else set(); wrong = sorted(have ^ set(names)); print("bake.tres is complete" if not wrong else "bake.tres is out of date: " + ", ".join(wrong)); sys.exit(bool(wrong))
text = ['[gd_resource type="Resource" format=3]\n'] + [f'[ext_resource type="Shader" path="res://assets/shaders/{n}.gdshader" id="{n}"]' for n in names]
text += [f'\n[sub_resource type="ShaderMaterial" id="of_{n}"]\nshader = ExtResource("{n}")' for n in names] + ["\n[resource]\nmetadata/all = [" + ", ".join(f'SubResource("of_{n}")' for n in names) + "]\n"]
file.write_text("\n".join(text), encoding="utf-8", newline="\n"); print(len(names), "shaders")
