"""Barrow guardian arms: the notched bronze sword and the round shield. They reuse the part builders of the
weapons and shields kits (loaded from the sibling folders), with their own pitted bronze and rusted iron."""
import sys, os, math, importlib.util
import numpy as np

ROOT = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(ROOT, "..", "_lib"))
import mk, surf
from mk import beam_between, rod_between, lathe, rng, fbm, smooth


def _load(name, folder):
    spec = importlib.util.spec_from_file_location(name, os.path.join(ROOT, "..", folder, "common.py"))
    m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m)
    return m


W = _load("weapons_common", "weapons-by-tier")
S = _load("shields_common", "shields")
PIECES = {}


def piece(name, **opts):
    def deco(fn):
        o = dict(cage=0.012, ray=0.03, size=1024, ground_ao=False); o.update(opts)
        PIECES[name] = (fn, o)
        return fn
    return deco


def materials():
    mk.mat_iron("bronze", "#6f6a40", rust=0.12, metal=0.75, rough=0.74)
    mk.mat_iron("bronze_dark", "#5E5030", rust=0.0, metal=0.8, rough=0.72)
    mk.mat_iron("rust", "#6e4a34", rust=0.75, metal=0.45, rough=0.88)
    mk.mat_iron("iron", "#4A4440", rust=0.5, metal=0.7, rough=0.8)
    mk.mat_wood("plank", "#4A3A2C", dark=0.6, light=1.3, new=True)
    mk.mat_wood("plank_back", "#42342a", dark=0.6, light=1.3, new=True)
    surf.mat_plaster("strap", "#3f2c20", daub="#2e2019")
    mk.mat_rope("cord", "#6A5A3A")
