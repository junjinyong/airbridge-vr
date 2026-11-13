import math
import tempfile
from pathlib import Path
import unittest

import prepare_map as geo


class GeographicConversionTests(unittest.TestCase):
    def test_axes_and_round_trip_at_region_corners(self):
        for x, z in [(-1000, -1000), (1000, 1000), (0, 0)]:
            lat, lon = geo.geographic(x, z)
            a, b = geo.local(lat, lon)
            self.assertAlmostEqual(a, x, places=5)
            self.assertAlmostEqual(b, z, places=5)
        self.assertGreater(geo.geographic(10, 10)[0], geo.LAT)
        self.assertGreater(geo.geographic(10, 10)[1], geo.LON)

    def test_crossing_road_is_clipped_but_parallel_outside_road_is_removed(self):
        self.assertEqual(geo.clip_segment((-2000, 0), (2000, 0)), [(-1000, 0), (1000, 0)])
        self.assertIsNone(geo.clip_segment((-2000, 1100), (2000, 1100)))

    def test_building_crossing_boundary_retains_polygon_winding_and_area(self):
        polygon = geo.clip_polygon([(900, -100), (1100, -100), (1100, 100), (900, 100)])
        self.assertAlmostEqual(geo.signed_area(polygon), 20000)
        self.assertTrue(all(-1000 <= x <= 1000 and -1000 <= z <= 1000 for x, z in polygon))

    def test_height_units_and_missing_height_are_explicit(self):
        self.assertAlmostEqual(geo.building_height({'height': '10 ft'})[0], 3.048)
        self.assertEqual(geo.building_height({'building:levels': '3'}), (9, True))
        self.assertEqual(geo.building_height({}), (6, True))

    def test_missing_way_nodes_are_rejected(self):
        with tempfile.TemporaryDirectory() as folder:
            path = Path(folder) / 'map.osm'
            path.write_text('<osm><way id="1"><nd ref="999"/></way></osm>')
            with self.assertRaises(ValueError):
                geo.parse_osm_xml(path)


if __name__ == '__main__':
    unittest.main()
