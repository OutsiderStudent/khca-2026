use std::{env, fs, time::Instant};

fn evaluate(volume: f64, speed: Option<f64>) -> (Option<f64>, u8) {
    const TOLERANCE: f64 = 1e-9;
    if volume > 3000.0 + TOLERANCE {
        return (None, 5);
    }
    let density = speed.map(|s| volume / (2.0 * s));
    let limits = if density.is_some() {
        [7.5, 12.5, 17.5, 25.0, 37.5]
    } else {
        [1000.0, 1500.0, 2000.0, 2500.0, 3000.0]
    };
    let measure = density.unwrap_or(volume);
    let grade = limits.iter().position(|limit| measure <= limit + TOLERANCE).unwrap_or(5);
    (density, grade as u8)
}

fn main() {
    let path = env::args().nth(1).expect("fixture path");
    let content = fs::read_to_string(path).unwrap();
    let cases: Vec<_> = content.lines().skip(1).filter_map(|line| {
        let fields: Vec<_> = line.split(',').collect();
        if fields[1] != "1" {
            return None;
        }
        let flow = fields[11].parse::<f64>().unwrap() + fields[12].parse::<f64>().unwrap();
        let speed = fields[14].parse::<f64>().ok();
        let phf = fields[13].parse::<f64>().unwrap();
        let volume = flow / phf;
        let expected = fields[15].parse::<f64>().unwrap();
        let (density, grade) = evaluate(volume, speed);
        assert!((density.unwrap_or(0.0) - expected).abs() < 1e-8, "{}", fields[0]);
        assert_eq!(b'A' + grade, fields[16].as_bytes()[0], "{}", fields[0]);
        Some((volume, speed))
    }).collect();
    assert_eq!(cases.len(), 33);
    assert_eq!(evaluate(660.0 / 0.22, Some(40.0)).1, 4);
    let repetitions = 300_000;
    for _ in 0..7 {
        let start = Instant::now();
        let mut checksum = 0u64;
        for _ in 0..repetitions {
            for &(volume, speed) in &cases {
                checksum += evaluate(volume, speed).1 as u64;
            }
        }
        println!("{:.3} ms  checksum={}", start.elapsed().as_secs_f64() * 1000.0, checksum);
    }
}
