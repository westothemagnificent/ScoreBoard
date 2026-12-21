shader_type canvas_item;

uniform float middle : hint_range(0.0, 1.0) = 0.5;
uniform float ratio : hint_range(0.0, 1.0) = 1.0;
uniform float sand : hint_range(0.0, 1.0) = 1.0;


void fragment() {
	//float section_top_sand = (ratio / 2.0);
	//float section_bottom_sand = (1.0 - (ratio / 2.0));
	
	//float section_top_sand = ((ratio / 2.0) + 0.5);
	//float section_bottom_sand = ((ratio / 2.0) + 0.5); // 1.0 - section_top_sand;
	
	float section_top_sand = ratio / 2.0;
	float section_bottom_sand = (1.0 - ratio) / 2.0; // 1.0 - section_top_sand;
	
	section_top_sand = mix(0.0, section_top_sand, sand);
	section_bottom_sand = mix(0.0, section_bottom_sand, sand);
	
	float section_top_fill = float(middle - section_top_sand < UV.y) * float(middle > UV.y);
	float section_bottom_fill = float(1.0 - section_bottom_sand < UV.y);
	
	float fill =  max(section_top_fill, section_bottom_fill);
	
	//fill = UV.y;
	
	COLOR = vec4(1.0, 1.0, 1.0, min(fill, COLOR.a));
}

//void light() {
//	// Called for every pixel for every light affecting the CanvasItem.
//	// Uncomment to replace the default light processing function with this one.
//}
