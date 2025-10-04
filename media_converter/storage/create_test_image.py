#!/usr/bin/env python3
"""
テスト用画像作成スクリプト
"""

from PIL import Image
import numpy as np
import os

def create_test_image():
    # 200x200のカラフルなテスト画像を作成
    width, height = 200, 200
    
    # RGB配列を作成
    image_array = np.zeros((height, width, 3), dtype=np.uint8)
    
    # グラデーション効果を作成
    for y in range(height):
        for x in range(width):
            # 位置に基づいて色を計算
            r = int((x / width) * 255)
            g = int((y / height) * 255) 
            b = int(((x + y) / (width + height)) * 255)
            
            image_array[y, x] = [r, g, b]
    
    # PILイメージに変換
    image = Image.fromarray(image_array, 'RGB')
    
    # 保存
    output_path = os.path.join(os.path.dirname(__file__), 'input', 'test_image.png')
    image.save(output_path)
    print(f"テスト画像を保存しました: {output_path}")
    
    return output_path

if __name__ == "__main__":
    create_test_image()