"""Sheet 1: the 56 loose stones, seven cuts in eight colours. Pivot at the centre of the girdle, table toward +Z."""
from common import *


def _reg(cut, colour, k):
    @piece("gem_%s_%s" % (cut, colour), size=256, cage=0.0003, ray=0.001, views=("34", "top"))
    def _f(seed=9000 + k):
        return [gem(colour, cut, seed=seed)]
    _f.__doc__ = "Loose %s, %s cut." % (colour, cut)


_k = 0
for _cut in CUTS:
    for _col in COLOURS:
        _reg(_cut, _col, _k); _k += 1
