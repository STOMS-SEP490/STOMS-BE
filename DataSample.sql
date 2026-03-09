-- =========================================================
-- STOMS - Sample Data Insert Script (FIXED v2)
-- CHANGES v2:
--   1. Mỗi team có 1 team leader là member có role_id = 2
--   2. Thêm users/members team leader cho đủ 4 team
--   3. Team leader đều có skills phù hợp
--   4. Team 3 (IoT) bổ sung thêm member cho đủ
-- =========================================================

-- =========================
-- A) ROLES
-- =========================
INSERT INTO roles (role_name) VALUES
  ('manager'),
  ('team leader'),
  ('program coordinator'),
  ('teacher'),
  ('ta');


-- =========================
-- B) USERS
-- Thêm 3 team leader mới (role_id=2) cho Team 1, 2, 3
-- Team 4 đã có teamleader@fpt.edu.vn (user_id=2, role_id=2)
-- =========================
INSERT INTO users (email, password_hash, is_active, role_id) VALUES
  -- user_id=1
  ('manager@fpt.edu.vn',          '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  1),
  -- user_id=2: Team Leader của Team 4 (Operations)
  ('teamleader@fpt.edu.vn',       '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  2),
  -- user_id=3
  ('pc1@fpt.edu.vn',              '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  3),
  -- user_id=4
  ('teacher1@fpt.edu.vn',         '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  4),
  -- user_id=5
  ('hauhnse183392@fpt.edu.vn',    '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  4),
  -- user_id=6
  ('teacher3@fpt.edu.vn',         '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  4),
  -- user_id=7
  ('ta1@fpt.edu.vn',              '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  5),
  -- user_id=8
  ('ta2@fpt.edu.vn',              '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  5),
  -- user_id=9
  ('ta3@fpt.edu.vn',              '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  5),
  -- user_id=10
  ('ta4@fpt.edu.vn',              '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  5),
  -- user_id=11
  ('pc2@fpt.edu.vn',              '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  3),
  -- user_id=12
  ('accban@fpt.edu.vn',           '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', false, 4),
  -- user_id=13: Team Leader của Team 1 (Robot & Automation) - MỚI
  ('tl.robot@fpt.edu.vn',         '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  2),
  -- user_id=14: Team Leader của Team 2 (AI & Machine Learning) - MỚI
  ('tl.ai@fpt.edu.vn',            '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  2),
  -- user_id=15: Team Leader của Team 3 (IoT & Electronics) - MỚI
  ('tl.iot@fpt.edu.vn',           '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  2),
  -- user_id=16: Teacher bổ sung cho Team 3 (IoT) - MỚI
  ('teacher.iot@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  4),
  -- user_id=17: TA bổ sung cho Team 3 (IoT) - MỚI
  ('ta.iot@fpt.edu.vn',           '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true,  5);


-- =========================
-- C) TEAMS
-- =========================
INSERT INTO teams (team_name) VALUES
  ('Team Robot & Automation'),
  ('Team AI & Machine Learning'),
  ('Team IoT & Electronics'),
  ('Team Operations');


-- =========================
-- D) MEMBERS
-- member_id=1..12: giữ nguyên
-- member_id=13: TL Team 1 (user_id=13)
-- member_id=14: TL Team 2 (user_id=14)
-- member_id=15: TL Team 3 (user_id=15)
-- member_id=16: Teacher Team 3 (user_id=16)
-- member_id=17: TA Team 3 (user_id=17)
-- =========================
INSERT INTO members (user_id, team_id, full_name, phone, address, cin, bank_code, bank_name, tax_number) VALUES
  -- Các member cũ (giữ nguyên)
  (1,  4, 'Huỳnh Quản Lý',        '0333006947', '123 Lê Lợi, Q1, TP.HCM',             '05560772701',  'TPB',  'TP Bank',     NULL),
  (2,  4, 'Nguyễn Văn Minh',      '0901234567', '123 Lê Lợi, Q1, TP.HCM',             '079201001234', 'VCB',  'Vietcombank', NULL),
  (3,  4, 'Trần Thị Lan',         '0912345678', '45 Nguyễn Huệ, Q1, TP.HCM',          '079201005678', 'TCB',  'Techcombank', NULL),
  (4,  1, 'Lê Hoàng Nam',         '0923456789', '78 Cách Mạng Tháng 8, Q3, TP.HCM',   '079201009012', 'VCB',  'Vietcombank', '8201234567'),
  (5,  1, 'Phạm Thị Thu',         '0934567890', '22 Đinh Tiên Hoàng, BT, TP.HCM',     '079201003456', 'ACB',  'ACB',         '8201234568'),
  (6,  2, 'Hoàng Minh Khoa',      '0945678901', '99 Hoàng Diệu, Q4, TP.HCM',          '079201007890', 'MB',   'MB Bank',     '8201234569'),
  (7,  1, 'Vũ Thanh Tùng',        '0956789012', '67 Trường Chinh, Tân Bình, TP.HCM',  '079201002345', 'VCB',  'Vietcombank', NULL),
  (8,  2, 'Đỗ Thị Hương',         '0967890123', '34 Lý Thường Kiệt, Q10, TP.HCM',     '079201006789', 'BIDV', 'BIDV',        NULL),
  (9,  3, 'Bùi Quang Hải',        '0978901234', '56 Phan Xích Long, PN, TP.HCM',      '079201001111', 'TCB',  'Techcombank', NULL),
  (10, 4, 'Đặng Thị Cẩm',         '0989012345', '11 Võ Văn Tần, Q3, TP.HCM',          '079201002222', 'ACB',  'ACB',         NULL),
  (11, 4, 'Trịnh Văn Đức',        '0990123456', '88 Bà Huyện Thanh Quan, Q3, TP.HCM', '079201003333', 'VCB',  'Vietcombank', NULL),
  (12, 3, 'Cao Thị Bích Ngọc',    '0901122334', '15 Sư Vạn Hạnh, Q10, TP.HCM',       '079201004444', 'MB',   'MB Bank',     '8201234570'),

  -- Team Leader mới (role_id=2) cho từng team
  -- member_id=13: TL Team 1 - Robot & Automation
  (13, 1, 'Đinh Anh Tuấn',        '0901333444', '25 Nguyễn Đình Chiểu, Q3, TP.HCM',  '079201005555', 'VCB',  'Vietcombank', NULL),
  -- member_id=14: TL Team 2 - AI & Machine Learning
  (14, 2, 'Lê Thị Phương Linh',   '0912444555', '58 Lê Văn Sỹ, Q3, TP.HCM',          '079201006666', 'TCB',  'Techcombank', NULL),
  -- member_id=15: TL Team 3 - IoT & Electronics
  (15, 3, 'Nguyễn Minh Quân',     '0923555666', '12 Đinh Bộ Lĩnh, BT, TP.HCM',       '079201007777', 'ACB',  'ACB',         NULL),

  -- Bổ sung member cho Team 3 (IoT) cho đủ
  -- member_id=16: Teacher Team 3
  (16, 3, 'Trần Văn Khải',        '0934666777', '30 Nơ Trang Long, BT, TP.HCM',       '079201008888', 'MB',   'MB Bank',     '8201234571'),
  -- member_id=17: TA Team 3
  (17, 3, 'Phan Thị Mỹ Linh',     '0945777888', '77 Phan Văn Trị, GV, TP.HCM',        '079201009999', 'VCB',  'Vietcombank', NULL);

-- Gán leader đúng: mỗi team leader phải có role_id=2
-- Team 1: member_id=13 (user_id=13, role=team leader) ✓
-- Team 2: member_id=14 (user_id=14, role=team leader) ✓
-- Team 3: member_id=15 (user_id=15, role=team leader) ✓
-- Team 4: member_id=2  (user_id=2,  role=team leader) ✓
UPDATE teams SET leader_member_id = 13 WHERE team_id = 1;
UPDATE teams SET leader_member_id = 14 WHERE team_id = 2;
UPDATE teams SET leader_member_id = 15 WHERE team_id = 3;
UPDATE teams SET leader_member_id = 2  WHERE team_id = 4;


-- =========================
-- E) TOPICS
-- =========================
INSERT INTO topics (topic_name, description, is_active) VALUES
  ('Lập trình Robot',      'Các kỹ năng lập trình và điều khiển robot tự động hóa',             true),
  ('Trí tuệ nhân tạo',     'Ứng dụng AI và Machine Learning trong các bài toán thực tế',         true),
  ('Internet of Things',   'Kết nối thiết bị thông minh, cảm biến và hệ thống nhúng',           true),
  ('Drone & UAV',          'Thiết kế, lập trình và vận hành máy bay không người lái',           true),
  ('In 3D & Thiết kế',     'Thiết kế mô hình 3D và in ấn sản phẩm bằng máy in 3D',             true),
  ('Điện tử cơ bản',       'Nguyên lý điện tử, mạch điện và linh kiện cơ bản',                 true),
  ('Toán học ứng dụng',    'Toán học trong khoa học kỹ thuật: đại số tuyến tính, xác suất',     true),
  ('Tư duy sáng tạo STEM', 'Kỹ năng tư duy phản biện và giải quyết vấn đề theo hướng STEM',    true),
  ('Cánh tay Robot',       'Lập trình và điều khiển cánh tay robot công nghiệp và giáo dục',    true),
  ('Xử lý hình ảnh',       'Computer Vision và xử lý ảnh ứng dụng trong robot và AI',          true);


-- =========================
-- F) SKILLS
-- =========================
INSERT INTO skills (skill_name, description, is_active) VALUES
  ('Lập trình Python',          'Sử dụng Python để lập trình robot, AI và tự động hóa',           true),
  ('Lập trình C/C++ nhúng',     'Lập trình vi điều khiển Arduino, STM32',                         true),
  ('Lập trình Scratch/Blockly', 'Lập trình kéo thả cho học sinh cấp 2-3 mới bắt đầu',            true),
  ('Điều khiển robot LEGO',     'Sử dụng bộ kit LEGO Mindstorms/Spike để xây dựng robot',         true),
  ('Lập trình ROS',             'Robot Operating System - nền tảng phần mềm robot nâng cao',      true),
  ('Machine Learning cơ bản',   'Thuật toán học máy: phân loại, hồi quy, phân cụm',              true),
  ('Computer Vision',           'OpenCV, nhận dạng hình ảnh, phát hiện đối tượng',                true),
  ('Thiết kế mạch điện tử',     'KiCad, thiết kế và hàn mạch PCB',                               true),
  ('Thiết kế 3D (Fusion 360)',  'Thiết kế mô hình 3D cho robot và sản phẩm kỹ thuật',            true),
  ('Lập trình Drone',           'Mission Planner, ArduPilot, lập trình bay tự động',             true),
  ('IoT & Arduino',             'Kết nối cảm biến, WiFi, giao tiếp MQTT/HTTP',                   true),
  ('Xử lý dữ liệu & Excel',     'Phân tích dữ liệu, biểu đồ, báo cáo kết quả thực nghiệm',     true),
  ('Thuyết trình kỹ thuật',     'Trình bày dự án STEM trước học sinh và giáo viên',              true),
  ('Quản lý lớp học STEM',      'Kỹ năng tổ chức, quản lý học sinh trong môi trường thực hành', true),
  ('Vận hành thiết bị an toàn', 'Quy trình an toàn khi vận hành robot, drone và thiết bị điện', true);


-- =========================
-- G) MEMBER_SKILLS
-- =========================
INSERT INTO member_skills (member_id, skill_id, is_active) VALUES
  -- Lê Hoàng Nam (member_id=4) - chuyên Robot
  (4, 1, true), (4, 2, true), (4, 4, true), (4, 5, true), (4, 9, true), (4, 13, true), (4, 14, true),
  -- Phạm Thị Thu (member_id=5) - chuyên AI
  (5, 1, true), (5, 6, true), (5, 7, true), (5, 12, true), (5, 13, true),
  -- Hoàng Minh Khoa (member_id=6) - chuyên IoT/Drone
  (6, 2, true), (6, 8, true), (6, 10, true), (6, 11, true), (6, 15, true),
  -- Vũ Thanh Tùng (member_id=7) - TA
  (7, 1, true), (7, 3, true), (7, 4, true), (7, 14, true), (7, 15, true),
  -- Đỗ Thị Hương (member_id=8) - TA
  (8, 1, true), (8, 6, true), (8, 7, true), (8, 12, true),
  -- Bùi Quang Hải (member_id=9) - TA
  (9, 2, true), (9, 11, true), (9, 10, true), (9, 15, true),
  -- Cao Thị Bích Ngọc (member_id=12) - inactive
  (12, 1, false), (12, 9, false),

  -- Đinh Anh Tuấn (member_id=13) - TL Team 1: Robot & Automation
  (13, 1, true), (13, 2, true), (13, 4, true), (13, 5, true),
  (13, 9, true), (13, 13, true), (13, 14, true), (13, 15, true),

  -- Lê Thị Phương Linh (member_id=14) - TL Team 2: AI & ML
  (14, 1, true), (14, 6, true), (14, 7, true), (14, 10, true),
  (14, 12, true), (14, 13, true), (14, 14, true),

  -- Nguyễn Minh Quân (member_id=15) - TL Team 3: IoT & Electronics
  (15, 2, true), (15, 8, true), (15, 10, true), (15, 11, true),
  (15, 13, true), (15, 14, true), (15, 15, true),

  -- Trần Văn Khải (member_id=16) - Teacher Team 3
  (16, 2, true), (16, 11, true), (16, 8, true), (16, 15, true),

  -- Phan Thị Mỹ Linh (member_id=17) - TA Team 3
  (17, 2, true), (17, 11, true), (17, 15, true);


-- =========================
-- H) TEAM_TOPICS
-- =========================
INSERT INTO team_topics (team_id, topic_id, is_active) VALUES
  (1, 1,  true), (1, 9,  true), (1, 6, true),
  (2, 2,  true), (2, 7,  true), (2, 10, true),
  (3, 3,  true), (3, 4,  true), (3, 6, true),
  (4, 5,  true), (4, 8,  true);


-- =========================
-- I) COURSES
-- =========================
INSERT INTO courses (course_code, course_name, description, is_active) VALUES
  ('CRS-ROBOT-BAS', 'Robotics Cơ Bản',       'Khóa học nhập môn robot dành cho học sinh THPT chưa có kiến thức nền.', true),
  ('CRS-ROBOT-ADV', 'Robotics Nâng Cao',      'Khóa học chuyên sâu về lập trình robot tự hành và cánh tay robot.', true),
  ('CRS-AI-INT',    'AI & Machine Learning',  'Giới thiệu trí tuệ nhân tạo: học máy, xử lý hình ảnh bằng Python.', true),
  ('CRS-DRONE-FLY', 'Drone & Lập Trình Bay',  'Khóa học thiết kế, lắp ráp và lập trình drone.', true),
  ('CRS-IOT-BASIC', 'IoT Căn Bản',            'Kết nối thế giới thực với Internet: cảm biến, Arduino, ESP32, MQTT.', true),
  ('CRS-STEM-CAMP', 'STEM Summer Camp',        'Chương trình trải nghiệm STEM cường độ cao 5 ngày.', true);


-- =========================
-- J) SUBJECTS
-- =========================
INSERT INTO subjects (subject_code, subject_name, is_active, description, topic_id) VALUES
  ('SUB-R01', 'Lắp ráp Robot LEGO Spike',       true, 'Học sinh làm quen với bộ kit LEGO Spike Prime, lắp ráp robot theo hướng dẫn.',  1),
  ('SUB-R02', 'Lập trình Robot tránh vật cản',  true, 'Sử dụng cảm biến siêu âm và hồng ngoại để lập trình robot tránh vật cản.',     1),
  ('SUB-R03', 'Cánh tay Robot 6DOF',            true, 'Nguyên lý động học, lập trình điều khiển cánh tay robot 6 bậc tự do.',          9),
  ('SUB-A01', 'Python cho AI',                  true, 'Nền tảng Python: biến, vòng lặp, hàm, thư viện NumPy/Pandas.',                  2),
  ('SUB-A02', 'Nhận diện hình ảnh với OpenCV',  true, 'Xử lý ảnh cơ bản, phát hiện khuôn mặt và vật thể bằng OpenCV và Python.',      10),
  ('SUB-A03', 'Huấn luyện mô hình AI đơn giản', true, 'Teachable Machine, scikit-learn: học sinh tự huấn luyện mô hình phân loại ảnh.',2),
  ('SUB-D01', 'Cơ bản về Drone',                true, 'Nguyên lý bay, các bộ phận drone, quy định pháp luật và an toàn UAV.',          4),
  ('SUB-D02', 'Lập trình Drone tự động',        true, 'Sử dụng Tello SDK và Python để lập trình drone bay theo lộ trình tự động.',     4),
  ('SUB-I01', 'Arduino & Cảm biến',             true, 'Lập trình Arduino UNO, đọc cảm biến nhiệt độ, ánh sáng, khoảng cách.',         3),
  ('SUB-I02', 'Dự án Nhà thông minh IoT',       true, 'Xây dựng hệ thống nhà thông minh mini điều khiển qua smartphone.',             3),
  ('SUB-S01', 'Tư duy Thiết kế STEM',           true, 'Design Thinking: xác định vấn đề, ý tưởng, nguyên mẫu và kiểm thử.',           8),
  ('SUB-S02', 'In 3D & Thiết kế Sản phẩm',     true, 'Thiết kế mô hình 3D bằng Tinkercad/Fusion 360 và in sản phẩm thực tế.',        5);


-- =========================
-- K) COURSE_SUBJECTS
-- =========================
INSERT INTO course_subjects (course_id, subject_id, is_active) VALUES
  -- Robotics Cơ Bản
  (1, 1, true), (1, 2, true), (1, 11, true),
  -- Robotics Nâng Cao
  (2, 2, true), (2, 3, true),
  -- AI & ML
  (3, 4, true), (3, 5, true), (3, 6, true),
  -- Drone
  (4, 7, true), (4, 8, true),
  -- IoT
  (5, 9, true), (5, 10, true),
  -- STEM Camp
  (6, 1, true), (6, 4, true), (6, 7, true), (6, 12, true), (6, 11, true);


-- =========================
-- L) SUBJECT_SKILLS
-- =========================
INSERT INTO subject_skills (subject_id, skill_id, is_active) VALUES
  (1,  4, true), (1,  3, true),
  (2,  4, true), (2,  2, true),
  (3,  5, true), (3,  1, true), (3,  9, true),
  (4,  1, true), (4, 12, true),
  (5,  1, true), (5,  7, true),
  (6,  1, true), (6,  6, true),
  (7, 15, true),
  (8, 10, true), (8,  1, true),
  (9,  2, true), (9, 11, true),
  (10, 11, true),(10,  2, true),
  (11, 13, true),(11,  8, true),
  (12,  9, true),(12, 13, true);


-- =========================
-- M) EVENTS
-- =========================
INSERT INTO events (event_code, event_name, is_active, description) VALUES
  ('EVT-ROBOTCON-2025', 'Cuộc thi Robot FSTEM 2025',           true, 'Cuộc thi lập trình và điều khiển robot cấp trường cho học sinh THPT toàn TP.HCM.'),
  ('EVT-AIDAY-2025',    'AI Day - Ngày hội Trí tuệ nhân tạo',  true, 'Sự kiện trải nghiệm AI một ngày: workshop nhận diện khuôn mặt, chatbot, phân tích dữ liệu.'),
  ('EVT-DRONESHOW',     'Drone Light Show Workshop',            true, 'Workshop lập trình đội hình drone biểu diễn ánh sáng.'),
  ('EVT-STEMFEST-2025', 'STEM Festival 2025',                   true, 'Lễ hội STEM cuối năm: triển lãm dự án học sinh, trao giải thưởng sáng tạo.');


-- =========================
-- N) SUBJECT_SESSIONS
-- =========================
INSERT INTO subject_sessions (title, description, subject_id, duration, session_no) VALUES
  ('LEGO Spike - Buổi 1: Làm quen',        'Giới thiệu bộ kit, lắp ráp robot cơ bản theo hướng dẫn',                1, '2 hours', 1),
  ('LEGO Spike - Buổi 2: Cảm biến',        'Kết nối cảm biến màu, khoảng cách vào robot LEGO',                      1, '2 hours', 2),
  ('LEGO Spike - Buổi 3: Lập trình',       'Lập trình Scratch/Python lite điều khiển robot',                        1, '2 hours', 3),
  ('LEGO Spike - Buổi 4: Dự án',           'Học sinh tự xây dựng robot giải một thử thách mini',                    1, '2 hours', 4),
  ('Tránh vật cản - B1: Cảm biến SR04',    'Tìm hiểu cảm biến siêu âm HC-SR04, đo khoảng cách',                    2, '2 hours', 1),
  ('Tránh vật cản - B2: Lập trình logic',  'Thuật toán tránh vật cản đơn giản với điều kiện if-else',               2, '2 hours', 2),
  ('Tránh vật cản - B3: Cảm biến hồng ngoại','Kết hợp cảm biến IR để phát hiện vạch kẻ đường',                     2, '2 hours', 3),
  ('Tránh vật cản - B4: Tích hợp',         'Robot kết hợp nhiều cảm biến, chạy trên đường có chướng ngại vật',      2, '2 hours', 4),
  ('Tránh vật cản - B5: Thi đấu',          'Mini tournament: robot tránh vật cản trong vòng 3 phút',                2, '2 hours', 5),
  ('Python AI - B1: Biến & Kiểu dữ liệu',  'Cài đặt môi trường, biến số, chuỗi, danh sách trong Python',           4, '2 hours', 1),
  ('Python AI - B2: Vòng lặp & Hàm',       'For/while loop, định nghĩa hàm và tham số',                             4, '2 hours', 2),
  ('Python AI - B3: NumPy cơ bản',          'Array, ma trận và các phép tính số học với NumPy',                      4, '2 hours', 3),
  ('Drone Cơ Bản - B1: Lý thuyết',         'Nguyên lý bay, cấu tạo drone, quy định bay ở Việt Nam',                7, '2 hours', 1),
  ('Drone Cơ Bản - B2: Thực hành an toàn', 'Quy trình khởi động, hạ cánh, bay thử trong sân có lưới bảo vệ',       7, '2 hours', 2),
  ('Arduino - B1: Blink LED',              'Kết nối Arduino, lập trình LED nhấp nháy, nút nhấn',                    9, '2 hours', 1),
  ('Arduino - B2: Cảm biến nhiệt độ',      'Đọc dữ liệu DHT22, hiển thị trên Serial Monitor và LCD I2C',           9, '2 hours', 2),
  ('Arduino - B3: Servo & DC Motor',        'Điều khiển động cơ servo và DC motor qua PWM',                          9, '2 hours', 3);


-- =========================
-- O) EVENT_SESSIONS
-- =========================
INSERT INTO event_sessions (title, description, event_id, duration, session_no) VALUES
  ('Robot Con - Khai mạc & Giới thiệu luật', 'Lễ khai mạc, giới thiệu ban giám khảo và luật thi đấu robot',          1, '1 hour',  1),
  ('Robot Con - Vòng sơ loại',               'Các đội thi vòng sơ loại, robot hoàn thành bản đồ thử thách',           1, '3 hours', 2),
  ('Robot Con - Chung kết & Trao giải',      'Top 8 đội vào chung kết, trao giải và giao lưu',                        1, '2 hours', 3),
  ('AI Day - Workshop OpenCV',               'Học sinh trải nghiệm nhận dạng khuôn mặt và cảm xúc realtime',          2, '2 hours', 1),
  ('AI Day - Workshop Chatbot',              'Xây dựng chatbot đơn giản trả lời câu hỏi về STEM',                     2, '2 hours', 2),
  ('Drone Show - Lý thuyết đội hình',        'Giới thiệu cách lập trình đội hình drone đồng bộ',                      3, '1 hour',  1),
  ('Drone Show - Thực hành ngoài trời',      'Học sinh điều khiển drone theo đội hình đã lập trình',                  3, '3 hours', 2);


-- =========================
-- P) EVENT_SESSION_TOPICS & SKILLS
-- =========================
INSERT INTO event_session_topics (event_session_id, topic_id, is_active) VALUES
  (1, 1, true), (2, 1, true), (3, 1, true),
  (4, 2, true), (4, 10, true),
  (5, 2, true),
  (6, 4, true), (7, 4, true);

INSERT INTO event_session_skills (event_session_id, skill_id, is_active) VALUES
  (2, 4, true), (2, 2, true), (2, 5, true),
  (4, 7, true), (4, 1, true),
  (5, 1, true), (5, 6, true),
  (6, 10, true), (7, 10, true), (7, 15, true);


-- =========================
-- Q) CATEGORIES & EQUIPMENT
-- equipment.status: 1=AVAILABLE, 2=BORROWED, 3=DAMAGED, 4=LOST, 5=UNAVAILABLE
-- =========================
INSERT INTO categories (category_name, description) VALUES
  ('Robot Giáo Dục',       'Các bộ kit và robot dùng trong giảng dạy STEM cấp 3'),
  ('Drone & UAV',          'Máy bay không người lái phục vụ khóa học và sự kiện'),
  ('Thiết bị Điện tử',     'Arduino, Raspberry Pi, cảm biến và linh kiện điện tử'),
  ('Cánh tay Robot',       'Cánh tay robot công nghiệp và giáo dục'),
  ('Máy In 3D',            'Máy in 3D FDM và phụ kiện'),
  ('Thiết bị Trình chiếu', 'Màn hình, máy chiếu, smart TV cho phòng học STEM');

INSERT INTO equipment (category_id, sponsored_by, equipment_name, equipment_code, handover_minute, status, description, img_link) VALUES
  (1, 'FSTEM Foundation',  'LEGO Spike Prime Set #1',          'EQ-LEGO-SP-001', '15', 1, 'Bộ kit LEGO Spike Prime đầy đủ 523 chi tiết',                NULL),
  (1, 'FSTEM Foundation',  'LEGO Spike Prime Set #2',          'EQ-LEGO-SP-002', '15', 1, 'Bộ kit LEGO Spike Prime thứ hai',                            NULL),
  (1, 'FSTEM Foundation',  'LEGO Spike Prime Set #3',          'EQ-LEGO-SP-003', '15', 1, 'Bộ kit LEGO Spike Prime thứ ba',                             NULL),
  (1, 'FSTEM Foundation',  'LEGO Spike Prime Set #4',          'EQ-LEGO-SP-004', '15', 2, 'Đang cho mượn khóa học Robotics Cơ Bản',                     NULL),
  (1, 'Viettel Foundation','Robot mBot2 (Makeblock) #1',       'EQ-MBOT-001',    '20', 1, 'Robot lập trình mBot2 dùng Python/Scratch',                   NULL),
  (1, 'Viettel Foundation','Robot mBot2 (Makeblock) #2',       'EQ-MBOT-002',    '20', 1, 'Robot lập trình mBot2 - bộ số 2',                            NULL),
  (2, 'DJI Vietnam',       'DJI Tello EDU #1',                 'EQ-TELLO-001',   '10', 1, 'Drone DJI Tello dành cho giáo dục, lập trình Python SDK',    NULL),
  (2, 'DJI Vietnam',       'DJI Tello EDU #2',                 'EQ-TELLO-002',   '10', 1, 'Drone DJI Tello - chiếc số 2',                               NULL),
  (2, 'DJI Vietnam',       'DJI Tello EDU #3',                 'EQ-TELLO-003',   '10', 2, 'Đang sử dụng trong khóa Drone',                              NULL),
  (2, 'DJI Vietnam',       'DJI Tello EDU #4',                 'EQ-TELLO-004',   '10', 5, 'Đang bảo trì cánh quạt bị hỏng',                            NULL),
  (2, 'FSTEM Foundation',  'Drone đua mini (Eachine E010) #1', 'EQ-RACE-001',    '10', 1, 'Drone đua mini cho học sinh mới học điều khiển tay',          NULL),
  (4, 'ABB Vietnam',       'Cánh tay Robot uArm Swift Pro #1', 'EQ-UARM-001',    '30', 1, 'Cánh tay robot 4DOF uArm Swift Pro',                         NULL),
  (4, 'ABB Vietnam',       'Cánh tay Robot uArm Swift Pro #2', 'EQ-UARM-002',    '30', 1, 'Cánh tay robot uArm thứ 2',                                  NULL),
  (4, 'FSTEM Foundation',  'Cánh tay Robot Dobot Magician',    'EQ-DOBOT-001',   '30', 2, 'Dobot Magician 4DOF, kéo dài 320mm, chính xác 0.2mm',        NULL),
  (3, 'FSTEM Foundation',  'Bộ kit Arduino Starter #1',        'EQ-ARD-KIT-001', '10', 1, 'Arduino UNO R3 + bộ cảm biến 37 món + breadboard + dây nối', NULL),
  (3, 'FSTEM Foundation',  'Bộ kit Arduino Starter #2',        'EQ-ARD-KIT-002', '10', 1, 'Bộ kit Arduino thứ 2',                                       NULL),
  (3, 'FSTEM Foundation',  'Bộ kit Arduino Starter #3',        'EQ-ARD-KIT-003', '10', 1, 'Bộ kit Arduino thứ 3',                                       NULL),
  (3, 'FSTEM Foundation',  'Raspberry Pi 4 Model B (8GB) #1',  'EQ-RPI-001',     '15', 1, 'Raspberry Pi 4B 8GB RAM, thẻ SD 64GB, nguồn, case tản nhiệt', NULL),
  (3, 'FSTEM Foundation',  'Raspberry Pi 4 Model B (8GB) #2',  'EQ-RPI-002',     '15', 2, 'Đang được mượn, quá hạn trả',                                NULL),
  (5, 'Creality Vietnam',  'Máy in 3D Creality Ender 3 Pro #1','EQ-3DP-001',     '30', 1, 'Máy in 3D FDM Creality Ender 3 Pro, khổ in 220x220x250mm',   NULL),
  (5, 'Creality Vietnam',  'Máy in 3D Creality Ender 3 Pro #2','EQ-3DP-002',     '30', 5, 'Đang hiệu chỉnh bàn in',                                     NULL),
  (6, 'Samsung Vietnam',   'Smart TV Samsung 65" #1',           'EQ-TV-001',      '10', 1, 'Smart TV 65 inch 4K phòng học STEM A',                       NULL),
  (6, 'Samsung Vietnam',   'Smart TV Samsung 65" #2',           'EQ-TV-002',      '10', 1, 'Smart TV 65 inch 4K phòng học STEM B',                       NULL);


-- =========================
-- R) REQUESTS
-- status: 1=PENDING, 2=REJECTED, 3=APPROVED, 4=ASSIGNING, 5=PUBLIC, 6=COMPLETED, 7=CANCELLED
-- =========================
INSERT INTO requests (program_coordinator_id, subject_id, course_id, event_id, start_date, sessions_required,
                      request_code, request_name, customer_name, note, status,
                      approved_at, approved_by_member_id) VALUES
  (3, NULL, 1, NULL, '2025-02-10', 12,
   'REQ-2025-001', 'Khóa Robotics CB - THPT Lê Quý Đôn',   'THPT Lê Quý Đôn Q3',
   'Học sinh lớp 10, chưa có kiến thức STEM. Cần 6 bộ kit LEGO.', 3,
   '2025-02-05 09:00:00', 2),

  (11, NULL, 3, NULL, '2025-02-17', 15,
   'REQ-2025-002', 'AI & ML - THPT Nguyễn Thị Minh Khai',  'THPT Nguyễn Thị Minh Khai',
   'Học sinh lớp 11 chuyên Toán-Tin, đã biết Python cơ bản.', 3,
   '2025-02-10 10:30:00', 2),

  (3, NULL, 4, NULL, '2025-03-01', 9,
   'REQ-2025-003', 'Drone Workshop - THPT Trần Đại Nghĩa',  'THPT Trần Đại Nghĩa',
   'Học sinh lớp 12, cần thực hành bay outdoor.', 3,
   '2025-02-20 14:00:00', 2),

  (11, NULL, NULL, 1, '2025-03-15', 1,
   'REQ-2025-004', 'FSTEM Robot Contest 2025',               'FSTEM Internal Event',
   'Tổ chức cuộc thi robot nội bộ cho các trường đối tác tham dự.', 3,
   '2025-02-28 08:00:00', 1),

  (3, NULL, 5, NULL, '2025-04-01', 12,
   'REQ-2025-005', 'IoT Căn Bản - THPT Võ Thị Sáu',         'THPT Võ Thị Sáu',
   'Lớp chuyên lý, muốn học IoT và smart home project.', 4,
   NULL, NULL),

  (11, NULL, 6, NULL, '2025-06-15', 5,
   'REQ-2025-006', 'STEM Summer Camp 2025',                  'Trường Quốc tế BIS',
   '50 học sinh, cần camp 5 ngày full-day kết hợp nhiều chủ đề STEM.', 1,
   NULL, NULL);


-- =========================
-- S) SESSIONS
-- status: 1=PENDING, 2=APPROVED, 3=REJECTED, 4=ASSIGNING, 5=ASSIGNMENT_REJECTED,
--         6=ASSIGNED, 7=CANCELLED, 8=ONGOING, 9=COMPLETED
-- =========================
INSERT INTO sessions (request_id, session_no, start_at, end_at, notes, status,
                      subject_session_id, teachers_required, tas_required, location, is_online) VALUES
  -- REQ-001: Robotics CB tại THPT Lê Quý Đôn
  (1, 1, '2025-02-10 08:00:00', '2025-02-10 10:00:00', 'Buổi khai giảng, phát kit LEGO',        9, 1,  1, 1, 'THPT Lê Quý Đôn - Phòng STEM 101', false),
  (1, 2, '2025-02-13 08:00:00', '2025-02-13 10:00:00', 'Học cảm biến màu và khoảng cách',       9, 2,  1, 1, 'THPT Lê Quý Đôn - Phòng STEM 101', false),
  (1, 3, '2025-02-17 08:00:00', '2025-02-17 10:00:00', 'Lập trình Scratch điều khiển robot',    9, 3,  1, 1, 'THPT Lê Quý Đôn - Phòng STEM 101', false),
  (1, 4, '2025-02-20 08:00:00', '2025-02-20 10:00:00', 'Buổi thực hành dự án mini',             6, 4,  1, 1, 'THPT Lê Quý Đôn - Phòng STEM 101', false),

  -- REQ-002: AI tại THPT NTMK
  (2, 1, '2025-02-17 13:30:00', '2025-02-17 15:30:00', 'Giới thiệu Python và môi trường',       9, 10, 1, 1, 'THPT Nguyễn Thị Minh Khai - Lab 203', false),
  (2, 2, '2025-02-24 13:30:00', '2025-02-24 15:30:00', 'Vòng lặp và hàm Python',                9, 11, 1, 1, 'THPT Nguyễn Thị Minh Khai - Lab 203', false),
  (2, 3, '2025-03-03 13:30:00', '2025-03-03 15:30:00', 'NumPy arrays và phép tính ma trận',     6, 12, 1, 1, 'THPT Nguyễn Thị Minh Khai - Lab 203', false),

  -- REQ-003: Drone tại THPT Trần Đại Nghĩa
  (3, 1, '2025-03-01 08:00:00', '2025-03-01 10:00:00', 'Lý thuyết drone và an toàn bay',        6, 13, 1, 1, 'THPT Trần Đại Nghĩa - Phòng lý thuyết', false),
  (3, 2, '2025-03-04 08:00:00', '2025-03-04 10:00:00', 'Thực hành bay an toàn trong nhà',       6, 14, 1, 2, 'THPT Trần Đại Nghĩa - Sân thể dục',     false),

  -- REQ-004: Robot Contest
  (4, 1, '2025-03-15 07:00:00', '2025-03-15 18:00:00', 'Cuộc thi robot cả ngày',                6, NULL, 2, 3, 'FSTEM HQ - Hội trường lớn',            false);


-- =========================
-- T) TEAM_SESSIONS
-- =========================
INSERT INTO team_sessions (team_id, session_id, teachers_required, tas_required) VALUES
  (1, 1, 1, 1),
  (1, 2, 1, 1),
  (1, 3, 1, 1),
  (1, 4, 1, 1),
  (2, 5, 1, 1),
  (2, 6, 1, 1),
  (2, 7, 1, 1),
  (1, 8, 1, 1),
  (1, 9, 1, 2),
  (1, 10, 2, 3);


-- =========================
-- U) ASSIGNMENTS
-- status: 1=PENDING, 2=APPROVED, 3=REJECTED, 4=CANCELLED
-- assigned_by_member_id cập nhật theo TL mới của từng team
-- =========================
INSERT INTO assignments (session_id, staff_member_id, staff_role, status, assigned_by_member_id, assigned_at, reason) VALUES
  -- Session 1-4: Lê Hoàng Nam (member 4=teacher) + Vũ Thanh Tùng (member 7=TA)
  -- TL Team 1 = member_id=13 (Đinh Anh Tuấn)
  (1,  4, 'teacher', 2, 13, '2025-02-06 10:00:00', 'GV chuyên robot phụ trách'),
  (1,  7, 'ta',      2, 13, '2025-02-06 10:05:00', 'TA hỗ trợ học sinh lắp ráp'),
  (2,  4, 'teacher', 2, 13, '2025-02-06 10:00:00', NULL),
  (2,  7, 'ta',      2, 13, '2025-02-06 10:05:00', NULL),
  (3,  4, 'teacher', 2, 13, '2025-02-06 10:00:00', NULL),
  (3,  7, 'ta',      2, 13, '2025-02-06 10:05:00', NULL),
  (4,  4, 'teacher', 1, 13, '2025-02-06 10:00:00', NULL),
  (4,  7, 'ta',      1, 13, '2025-02-06 10:05:00', NULL),

  -- Session 5-7: AI -> Phạm Thị Thu (member 5=teacher) + Đỗ Thị Hương (member 8=TA)
  -- TL Team 2 = member_id=14 (Lê Thị Phương Linh)
  (5,  5, 'teacher', 2, 14, '2025-02-11 09:00:00', 'GV chuyên AI'),
  (5,  8, 'ta',      2, 14, '2025-02-11 09:05:00', 'TA hỗ trợ code Python'),
  (6,  5, 'teacher', 2, 14, '2025-02-11 09:00:00', NULL),
  (6,  8, 'ta',      2, 14, '2025-02-11 09:05:00', NULL),
  (7,  5, 'teacher', 1, 14, '2025-02-11 09:00:00', NULL),
  (7,  8, 'ta',      1, 14, '2025-02-11 09:05:00', NULL),

  -- Session 8-9: Drone -> Hoàng Minh Khoa (member 6=teacher) + Bùi Quang Hải (member 9=TA)
  -- TL Team 3 = member_id=15 (Nguyễn Minh Quân)
  (8,  6, 'teacher', 1, 15, '2025-02-22 14:00:00', 'GV chuyên drone'),
  (8,  9, 'ta',      1, 15, '2025-02-22 14:05:00', NULL);


-- =========================
-- V) ATTENDANCE
-- =========================
INSERT INTO attendance (member_id, session_id, checkin_at, checkout_at, attendance_by_member_id, note) VALUES
  (4, 1, '2025-02-10 07:55:00', '2025-02-10 10:05:00', 13, 'Đúng giờ'),
  (7, 1, '2025-02-10 07:58:00', '2025-02-10 10:02:00', 13, 'Đúng giờ'),
  (4, 2, '2025-02-13 08:00:00', '2025-02-13 10:00:00', 13, NULL),
  (7, 2, '2025-02-13 08:05:00', '2025-02-13 10:00:00', 13, 'Trễ 5 phút'),
  (4, 3, '2025-02-17 07:58:00', '2025-02-17 10:03:00', 13, NULL),
  (7, 3, '2025-02-17 08:00:00', '2025-02-17 10:00:00', 13, NULL),
  (5, 5, '2025-02-17 13:28:00', '2025-02-17 15:32:00', 14, NULL),
  (8, 5, '2025-02-17 13:30:00', '2025-02-17 15:30:00', 14, NULL),
  (5, 6, '2025-02-24 13:25:00', '2025-02-24 15:35:00', 14, NULL),
  (8, 6, '2025-02-24 13:30:00', '2025-02-24 15:30:00', 14, NULL);


-- =========================
-- W) RESERVATIONS & EQUIPMENT_RESERVATIONS
-- =========================
INSERT INTO reservations (created_by_member_id, start_at, end_at) VALUES
  (3,  '2025-02-10 07:30:00', '2025-02-10 10:30:00'),
  (3,  '2025-02-13 07:30:00', '2025-02-13 10:30:00'),
  (3,  '2025-02-17 07:30:00', '2025-02-17 10:30:00'),
  (11, '2025-02-17 13:00:00', '2025-02-17 16:00:00'),
  (3,  '2025-03-01 07:30:00', '2025-03-01 11:00:00'),
  (3,  '2025-03-04 07:30:00', '2025-03-04 11:00:00');

INSERT INTO equipment_reservations (reservation_id, equipment_id, is_temporarily_cancelled) VALUES
  (1, 1, false), (1, 2, false), (1, 3, false), (1, 4, false),
  (2, 1, false), (2, 2, false), (2, 3, false), (2, 4, false),
  (3, 1, false), (3, 2, false), (3, 3, false), (3, 4, true),
  (4, 15, false), (4, 16, false),
  (5, 7, false), (5, 8, false), (5, 11, false),
  (6, 7, false), (6, 8, false), (6, 9, false);


-- =========================
-- X) BORROWINGS & EQUIPMENT_BORROWINGS
-- borrowings.status: 1=BORROWED, 2=PARTIAL_RETURNED, 3=RETURNED, 4=OVERDUE
-- equipment_borrowings.status: 1=BORROWED, 2=RETURNED, 3=DAMAGED, 4=LOST
-- =========================
INSERT INTO borrowings (status, description, note, borrowed_by_member_id, lent_by_member_id, returned_due_date) VALUES
  (3, 'Mượn LEGO Spike cho khóa Robot CB',  'Trả đúng hạn, tình trạng tốt',          4, 9, '2025-02-21 17:00:00'),
  (1, 'Mượn Dobot Magician thực hành',       'GV Lê Hoàng Nam mượn cho demo lớp',     4, 9, '2025-03-07 17:00:00'),
  (4, 'Mượn Raspberry Pi cho dự án IoT',    'Quá hạn 3 ngày, đã nhắc nhở qua email', 5, 9, '2025-02-14 17:00:00');

INSERT INTO equipment_borrowings (borrowing_id, equipment_id, status, checkout_at, checkin_at, received_by_member_id) VALUES
  (1, 1,  2, '2025-02-10 07:00:00', '2025-02-20 17:30:00', 9),
  (1, 2,  2, '2025-02-10 07:00:00', '2025-02-20 17:30:00', 9),
  (2, 14, 1, '2025-02-24 09:00:00', NULL,                  NULL),
  (3, 19, 1, '2025-02-07 14:00:00', NULL,                  NULL);


-- =========================
-- Y) CONTRACTS & TASK_REPORTS & TRANSACTIONS
-- =========================
INSERT INTO contracts (created_by_member_id, session_id, amount, contract_code, is_paid) VALUES
  (2, 1, 2500000, 'CTR-2025-001-S1', true),
  (2, 2, 2500000, 'CTR-2025-001-S2', true),
  (2, 3, 2500000, 'CTR-2025-001-S3', true),
  (2, 5, 3000000, 'CTR-2025-002-S1', true),
  (2, 6, 3000000, 'CTR-2025-002-S2', true);

INSERT INTO task_reports (member_id, request_id, session_id, title, description, start_at, end_at) VALUES
  (4, 1, 1, 'Báo cáo buổi 1 - Lê Quý Đôn',  'Học sinh tham gia đầy đủ, lắp ráp được robot cơ bản',  '2025-02-10 08:00:00', '2025-02-10 10:00:00'),
  (4, 1, 2, 'Báo cáo buổi 2 - Lê Quý Đôn',  'Học sinh hiểu được cảm biến, 2 nhóm gặp khó khăn',     '2025-02-13 08:00:00', '2025-02-13 10:00:00'),
  (5, 2, 5, 'Báo cáo AI buổi 1 - NTMK',      'Python căn bản đi tốt, học sinh hứng thú',              '2025-02-17 13:30:00', '2025-02-17 15:30:00');

INSERT INTO transactions (amount, member_id, type, task_report_id, description, approval_status, approved_by_member_id, approved_at) VALUES
  (2500000, 4, 1, 1, 'Thanh toán buổi 1 khóa Robotics CB - THPT Lê Quý Đôn',  2, 2, '2025-02-11 09:00:00'),
  (2500000, 4, 1, 2, 'Thanh toán buổi 2 khóa Robotics CB - THPT Lê Quý Đôn',  2, 2, '2025-02-14 09:00:00'),
  (3000000, 5, 1, 3, 'Thanh toán buổi 1 khóa AI - THPT Nguyễn Thị Minh Khai', 2, 2, '2025-02-18 10:00:00'),
  (500000,  7, 2, NULL,'Chi phí mua phụ kiện cảm biến Arduino bổ sung',         2, 2, '2025-02-15 14:00:00'),
  (200000,  7, 2, NULL,'Chi phí in tài liệu học sinh 30 bộ',                    1, NULL, NULL);


-- =========================================================
-- Z) NOTIFICATIONS
-- member_id mapping (updated):
--   1=Huỳnh Quản Lý (manager)
--   2=Nguyễn Văn Minh (TL Team 4 - Operations)
--   3=Trần Thị Lan (PC), 4=Lê Hoàng Nam (teacher), 5=Phạm Thị Thu (teacher)
--   6=Hoàng Minh Khoa (teacher), 7=Vũ Thanh Tùng (TA), 8=Đỗ Thị Hương (TA)
--   9=Bùi Quang Hải (TA), 10=Đặng Thị Cẩm, 11=Trịnh Văn Đức (PC)
--   12=Cao Thị Bích Ngọc, 13=Đinh Anh Tuấn (TL Team 1)
--   14=Lê Thị Phương Linh (TL Team 2), 15=Nguyễn Minh Quân (TL Team 3)
-- =========================================================
INSERT INTO notifications (member_id, type, title, message, created_at, read_at) VALUES

  -- 1. ASSIGNMENT - TL mới phân công
  (4,  'ASSIGNMENT', 'Bạn được phân công dạy buổi học',
   'Team leader Đinh Anh Tuấn đã phân công bạn dạy buổi 4 - Robotics CB tại THPT Lê Quý Đôn vào 20/02/2025 (08:00 - 10:00). Vui lòng xác nhận trong vòng 24h.',
   '2025-02-06 10:00:00', '2025-02-06 11:30:00'),

  (7,  'ASSIGNMENT', 'Bạn được phân công làm TA',
   'Team leader Đinh Anh Tuấn đã phân công bạn làm TA buổi 4 - Robotics CB tại THPT Lê Quý Đôn vào 20/02/2025 (08:00 - 10:00). Vui lòng xác nhận trong vòng 24h.',
   '2025-02-06 10:05:00', NULL),

  (5,  'ASSIGNMENT', 'Bạn được phân công dạy buổi học',
   'Team leader Lê Thị Phương Linh đã phân công bạn dạy buổi 3 AI - THPT Nguyễn Thị Minh Khai vào 03/03/2025 (13:30 - 15:30). Vui lòng xác nhận trong vòng 24h.',
   '2025-02-11 09:00:00', '2025-02-11 09:45:00'),

  (6,  'ASSIGNMENT', 'Bạn được phân công dạy buổi học',
   'Team leader Nguyễn Minh Quân đã phân công bạn dạy buổi 1 Drone - THPT Trần Đại Nghĩa vào 01/03/2025 (08:00 - 10:00). Môn: Cơ bản về Drone. Vui lòng xác nhận.',
   '2025-02-22 14:00:00', NULL),

  (4,  'ASSIGNMENT', 'Phân công của bạn đã được duyệt',
   'Manager Huỳnh Quản Lý đã phê duyệt phân công dạy buổi 1, 2, 3 Robotics CB tại THPT Lê Quý Đôn. Lịch dạy đã được xác nhận chính thức.',
   '2025-02-07 08:30:00', '2025-02-07 09:00:00'),

  (5,  'ASSIGNMENT', 'Phân công của bạn đã được duyệt',
   'Manager Huỳnh Quản Lý đã phê duyệt phân công dạy buổi 1, 2 AI & ML tại THPT Nguyễn Thị Minh Khai. Lịch dạy đã được xác nhận chính thức.',
   '2025-02-12 09:00:00', '2025-02-12 10:00:00'),

  (8,  'ASSIGNMENT', 'Phân công của bạn bị từ chối',
   'Manager Huỳnh Quản Lý đã từ chối phân công làm TA buổi 3 AI (03/03/2025). Lý do: Thành viên đã có lịch trùng ở sự kiện khác. Vui lòng liên hệ team leader để sắp xếp lại.',
   '2025-02-12 10:30:00', NULL),

  -- 2. BORROWING
  (4,  'BORROWING', 'Tạo phiếu mượn thiết bị thành công',
   'Phiếu mượn đã được tạo: LEGO Spike Prime Set #1, #2 (EQ-LEGO-SP-001, EQ-LEGO-SP-002). Người cho mượn: Bùi Quang Hải. Thời gian nhận: 10/02/2025 07:00. Hạn trả: 21/02/2025 17:00.',
   '2025-02-09 15:00:00', '2025-02-09 15:30:00'),

  (4,  'BORROWING', 'Tạo phiếu mượn thiết bị thành công',
   'Phiếu mượn đã được tạo: Cánh tay Robot Dobot Magician (EQ-DOBOT-001). Người cho mượn: Bùi Quang Hải. Thời gian nhận: 24/02/2025 09:00. Hạn trả: 07/03/2025 17:00.',
   '2025-02-23 14:00:00', '2025-02-23 14:20:00'),

  (5,  'BORROWING', 'Tạo phiếu mượn thiết bị thành công',
   'Phiếu mượn đã được tạo: Raspberry Pi 4 Model B 8GB #2 (EQ-RPI-002). Người cho mượn: Bùi Quang Hải. Thời gian nhận: 07/02/2025 14:00. Hạn trả: 14/02/2025 17:00.',
   '2025-02-07 13:00:00', '2025-02-07 13:15:00'),

  (9,  'BORROWING', 'Có phiếu mượn thiết bị mới cần xử lý',
   'Phạm Thị Thu đã đăng ký mượn Raspberry Pi 4 Model B 8GB #2 (EQ-RPI-002). Thời gian cho mượn: 07/02/2025 14:00. Vui lòng bàn giao thiết bị đúng giờ.',
   '2025-02-07 13:00:00', '2025-02-07 13:30:00'),

  -- 3. EQUIPMENT BORROWING
  (4,  'EQUIPMENT_BORROWING', 'Cập nhật trạng thái thiết bị mượn',
   'Thiết bị LEGO Spike Prime Set #1, #2 đã được ghi nhận TRẢ (RETURNED) lúc 20/02/2025 17:30. Người nhận trả: Bùi Quang Hải. Tình trạng thiết bị: tốt.',
   '2025-02-20 17:35:00', '2025-02-20 18:00:00'),

  (1,  'EQUIPMENT_BORROWING', 'Cảnh báo: Thiết bị quá hạn trả',
   'Raspberry Pi 4 Model B 8GB #2 (EQ-RPI-002) đã quá hạn trả 3 ngày (hạn trả: 14/02/2025). Người mượn: Phạm Thị Thu. Vui lòng xử lý và nhắc nhở.',
   '2025-02-17 08:00:00', '2025-02-17 09:00:00'),

  (5,  'EQUIPMENT_BORROWING', 'Nhắc nhở: Thiết bị sắp đến hạn trả',
   'Raspberry Pi 4 Model B 8GB #2 (EQ-RPI-002) của bạn sẽ đến hạn trả vào ngày mai 14/02/2025 17:00. Vui lòng chuẩn bị trả thiết bị đúng hạn.',
   '2025-02-13 09:00:00', NULL),

  -- 4. MEMBER
  (7,  'MEMBER', 'Bạn đã được chuyển sang team mới',
   'Manager Huỳnh Quản Lý đã cập nhật: Bạn (Vũ Thanh Tùng) được chuyển từ Team AI & Machine Learning sang Team Robot & Automation. Hiệu lực từ 01/03/2025.',
   '2025-02-28 10:00:00', '2025-02-28 10:30:00'),

  (12, 'MEMBER', 'Team của bạn đã được cập nhật',
   'Team leader Nguyễn Minh Quân đã cập nhật: Bạn (Cao Thị Bích Ngọc) được thêm vào Team IoT & Electronics. Liên hệ team leader để biết thêm thông tin.',
   '2025-02-15 14:00:00', NULL),

  -- 5. REQUEST
  (1,  'REQUEST', 'Có yêu cầu mới cần xét duyệt',
   'PC Trần Thị Lan vừa tạo yêu cầu mới REQ-2025-005: "IoT Căn Bản - THPT Võ Thị Sáu". Khách hàng: THPT Võ Thị Sáu. Số buổi: 12. Ngày bắt đầu dự kiến: 01/04/2025. Vui lòng xem xét và phê duyệt.',
   '2025-03-20 09:00:00', '2025-03-20 09:30:00'),

  (3,  'REQUEST', 'Tạo yêu cầu thành công',
   'Yêu cầu REQ-2025-005 "IoT Căn Bản - THPT Võ Thị Sáu" đã được gửi đi thành công và đang chờ phê duyệt từ Manager.',
   '2025-03-20 09:00:00', '2025-03-20 09:05:00'),

  (11, 'REQUEST', 'Yêu cầu của bạn bị từ chối',
   'Manager Huỳnh Quản Lý đã từ chối yêu cầu REQ-2025-006 "STEM Summer Camp 2025". Lý do: Nguồn lực giảng viên không đủ đáp ứng 50 học sinh trong thời gian này. Vui lòng điều chỉnh và gửi lại.',
   '2025-03-25 15:00:00', NULL),

  (3,  'REQUEST', 'Yêu cầu của bạn đã được duyệt',
   'Manager Huỳnh Quản Lý đã phê duyệt yêu cầu REQ-2025-001 "Khóa Robotics CB - THPT Lê Quý Đôn". Hệ thống bắt đầu phân công giáo viên và TA. Bạn sẽ nhận thông báo khi hoàn tất.',
   '2025-02-05 09:00:00', '2025-02-05 09:30:00'),

  (11, 'REQUEST', 'Yêu cầu của bạn đã được duyệt',
   'Manager Huỳnh Quản Lý đã phê duyệt yêu cầu REQ-2025-002 "AI & ML - THPT Nguyễn Thị Minh Khai". Hệ thống bắt đầu phân công giáo viên. Số buổi: 15, bắt đầu 17/02/2025.',
   '2025-02-10 10:30:00', '2025-02-10 11:00:00'),

  -- 6. SESSION
  (4,  'SESSION', 'Thông tin buổi học đã được cập nhật',
   'PC Trần Thị Lan đã cập nhật buổi 2 - Robotics CB (13/02/2025): Phòng học thay đổi từ Phòng STEM 101 sang Phòng STEM 102. Thời gian không thay đổi. Vui lòng lưu ý.',
   '2025-02-11 16:00:00', '2025-02-11 16:30:00'),

  (7,  'SESSION', 'Thông tin buổi học đã được cập nhật',
   'PC Trần Thị Lan đã cập nhật buổi 2 - Robotics CB (13/02/2025): Phòng học thay đổi sang Phòng STEM 102. Đề nghị TA chuẩn bị thiết bị tại địa điểm mới.',
   '2025-02-11 16:00:00', NULL),

  (4,  'SESSION', 'Buổi học đã bị hủy',
   'PC Trịnh Văn Đức đã hủy buổi 3 AI & ML - THPT Nguyễn Thị Minh Khai (03/03/2025). Lý do: Trường có sự kiện nội bộ đột xuất. Buổi học sẽ được dời lịch, thông báo sau.',
   '2025-02-28 17:00:00', '2025-02-28 17:30:00'),

  (8,  'SESSION', 'Buổi học đã bị hủy',
   'PC Trịnh Văn Đức đã hủy buổi 3 AI & ML - THPT Nguyễn Thị Minh Khai (03/03/2025). Lý do: Trường có sự kiện nội bộ đột xuất. TA không cần đến hôm đó.',
   '2025-02-28 17:00:00', NULL),

  -- 7. SKILL
  (13, 'SKILL', 'Kỹ năng mới được gán cho bạn',
   'Manager Huỳnh Quản Lý đã gán kỹ năng "Lập trình ROS" cho hồ sơ của bạn (Đinh Anh Tuấn). Kỹ năng này sẽ được xem xét khi phân công các buổi học Robotics nâng cao.',
   '2025-02-20 10:00:00', '2025-02-20 10:30:00'),

  (9,  'SKILL', 'Kỹ năng mới được gán cho bạn',
   'Team leader Nguyễn Minh Quân đã gán kỹ năng "Vận hành thiết bị an toàn" cho hồ sơ của bạn. Kỹ năng này giúp bạn được ưu tiên cho các buổi thực hành thiết bị.',
   '2025-02-18 14:00:00', '2025-02-18 14:30:00'),

  -- 8. TEAM
  (1,  'TEAM', 'Thông tin team đã được cập nhật',
   'Manager Huỳnh Quản Lý đã cập nhật Team Robot & Automation: Team leader mới là Đinh Anh Tuấn. Hiệu lực từ 01/02/2025.',
   '2025-02-01 09:00:00', '2025-02-01 09:30:00'),

  (4,  'TEAM', 'Team leader của team bạn đã thay đổi',
   'Team Robot & Automation vừa được cập nhật leader mới: Đinh Anh Tuấn. Mọi yêu cầu phân công sẽ được gửi đến leader mới. Hiệu lực từ 01/02/2025.',
   '2025-02-01 09:00:00', NULL),

  (6,  'TEAM', 'Topic của team bạn đã được cập nhật',
   'Manager Huỳnh Quản Lý đã thêm topic "Xử lý hình ảnh" vào Team AI & Machine Learning. Team của bạn sẽ được ưu tiên nhận các yêu cầu liên quan đến Computer Vision.',
   '2025-02-25 11:00:00', '2025-02-25 11:30:00'),

  -- 9. TRANSACTION
  (4,  'TRANSACTION', 'Giao dịch mới đã được tạo',
   'Giao dịch CONTRIBUTE đã được tạo: 2,500,000 VND - Thanh toán buổi 1 Robotics CB tại THPT Lê Quý Đôn. Đang chờ phê duyệt từ Manager.',
   '2025-02-10 11:00:00', '2025-02-10 11:15:00'),

  (7,  'TRANSACTION', 'Giao dịch mới đã được tạo',
   'Giao dịch EXPENSE đã được tạo: 200,000 VND - Chi phí in tài liệu học sinh 30 bộ. Đang chờ phê duyệt từ Manager. Vui lòng đính kèm hóa đơn nếu cần.',
   '2025-02-14 10:00:00', '2025-02-14 10:10:00'),

  (7,  'TRANSACTION', 'Thông tin giao dịch đã được cập nhật',
   'Giao dịch EXPENSE (Chi phí in tài liệu) đã được cập nhật: Số tiền điều chỉnh từ 180,000 VND lên 200,000 VND. Lý do: Bổ sung 5 bộ tài liệu cho giáo viên trường.',
   '2025-02-14 10:30:00', NULL),

  (4,  'TRANSACTION', 'Giao dịch của bạn đã được duyệt',
   'Manager Huỳnh Quản Lý đã phê duyệt giao dịch CONTRIBUTE 2,500,000 VND (Thanh toán buổi 1 Robotics CB). Số tiền sẽ được cộng vào quỹ nhóm.',
   '2025-02-11 09:00:00', '2025-02-11 09:30:00'),

  (4,  'TRANSACTION', 'Giao dịch của bạn đã được duyệt',
   'Manager Huỳnh Quản Lý đã phê duyệt giao dịch CONTRIBUTE 2,500,000 VND (Thanh toán buổi 2 Robotics CB). Quỹ nhóm hiện tại: 5,000,000 VND.',
   '2025-02-14 09:00:00', '2025-02-14 09:30:00'),

  (7,  'TRANSACTION', 'Giao dịch của bạn bị từ chối',
   'Manager Huỳnh Quản Lý đã từ chối giao dịch EXPENSE 500,000 VND (Chi phí mua phụ kiện cảm biến Arduino). Lý do: Cần bổ sung hóa đơn mua hàng hợp lệ. Vui lòng gửi lại kèm chứng từ.',
   '2025-02-16 10:00:00', NULL),

  -- 10. USER
  (12, 'USER', 'Vai trò tài khoản của bạn đã được thay đổi',
   'Manager Huỳnh Quản Lý đã cập nhật vai trò tài khoản của bạn (Cao Thị Bích Ngọc) từ "teacher" sang "ta". Các quyền truy cập hệ thống đã được điều chỉnh theo vai trò mới.',
   '2025-02-20 16:00:00', NULL),

  (7,  'USER', 'Vai trò tài khoản của bạn đã được thay đổi',
   'Manager Huỳnh Quản Lý đã cập nhật vai trò tài khoản của bạn (Vũ Thanh Tùng) từ "ta" sang "teacher". Bạn sẽ có thêm quyền xem hợp đồng và báo cáo buổi dạy.',
   '2025-03-01 09:00:00', '2025-03-01 09:30:00');


-- =========================
-- AUDIT LOGS
-- =========================
INSERT INTO audit_logs (user_id, action, entity_type, entity_id, description) VALUES
  (2, 'APPROVE_REQUEST',    13, 1,  'Phê duyệt yêu cầu REQ-2025-001 khóa Robotics CB tại THPT Lê Quý Đôn'),
  (2, 'APPROVE_REQUEST',    13, 2,  'Phê duyệt yêu cầu REQ-2025-002 AI & ML tại THPT Nguyễn Thị Minh Khai'),
  (2, 'APPROVE_REQUEST',    13, 3,  'Phê duyệt yêu cầu REQ-2025-003 Drone tại THPT Trần Đại Nghĩa'),
  (13,'CREATE_ASSIGNMENT',   1, 1,  'TL Đinh Anh Tuấn phân công GV Lê Hoàng Nam dạy buổi 1 REQ-001'),
  (14,'CREATE_ASSIGNMENT',   1, 9,  'TL Lê Thị Phương Linh phân công GV Phạm Thị Thu dạy buổi 1 AI REQ-002'),
  (15,'CREATE_ASSIGNMENT',   1, 15, 'TL Nguyễn Minh Quân phân công GV Hoàng Minh Khoa dạy Drone REQ-003'),
  (2, 'APPROVE_TRANSACTION', 22, 1, 'Duyệt thanh toán 2,500,000 VND buổi 1 Robotics CB'),
  (3, 'CREATE_REQUEST',     13, 5,  'Tạo yêu cầu mới REQ-2025-005 IoT cho THPT Võ Thị Sáu'),
  (9, 'LEND_EQUIPMENT',      8, 2,  'Cho mượn Dobot Magician EQ-DOBOT-001 cho GV Lê Hoàng Nam');