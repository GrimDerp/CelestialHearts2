import cv2
import numpy as np
import json
import os
import sys
from PIL import Image

def process_vision(image_path):
    """
    Processes an image to extract basic 'vision' metadata.
    In a real production scenario, you'd plug in a model like YOLO or CLIP here.
    For now, let's do something 'neat' that keeps things lean:
    1. Get dimensions
    2. Get dominant colors (basic)
    3. Edge detection summary (complexity)
    """
    if not os.path.exists(image_path):
        return {"error": "File not found"}

    # Load image
    img = cv2.imread(image_path)
    if img is None:
        return {"error": "Could not decode image"}

    # Get basic info
    height, width, channels = img.shape
    
    # Convert to HSV for color analysis
    hsv = cv2.cvtColor(img, cv2.COLOR_BGR2HSV)
    avg_hsv = cv2.mean(hsv)[0]
    avg_s = cv2.mean(hsv)[1]
    avg_v = cv2.mean(hsv)[2]

    # Simple edge detection to gauge 'complexity'
    gray = cv2.cvtColor(img, cv2.COLOR_BGR2GRAY)
    edges = cv2.Canny(gray, 100, 200)
    edge_density = (np.count_nonzero(edges) / (height * width)) * 100

    # Construct the 'lean' vision report
    report = {
        "status": "success",
        "metadata": {
            "dimensions": {"width": width, "height": height},
            "color_profile": {
                "avg_h": round(avg_hsv, 2),
                "avg_s": round(avg_s, 2),
                "avg_v": round(avg_v, 2)
            },
            "complexity_score": round(edge_density, 2),
            "file_path": os.path.abspath(image_path)
        }
    }

    return report

if __name__ == "__main__":
    if len(sys.argv) < 2:
        print(json.dumps({"error": "No image path provided"}))
        sys.exit(1)

    img_path = sys.argv[1]
    result = process_vision(img_path)
    print(json.dumps(result, indent=2))
