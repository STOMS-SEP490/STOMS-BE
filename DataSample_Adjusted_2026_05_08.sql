-- =========================================================
--  STOMS - Sample Data Insert Script (v11 - adjusted to 08/05/2026)
--  Ngày tham chiếu mới: 08/05/2026
--  Phạm vi thời gian: ±1 tuần (01/05/2026 ~ 15/05/2026)
--
--  REQUEST CASES:
--  REQ-001 (id=1): COMPLETED   — 3 sessions COMPLETED, task_report, expense
--  REQ-002 (id=2): CANCELLED   — Manager cancel sau Published, sessions Assigned→Cancelled
--  REQ-003 (id=3): PUBLISHED   — 3 sessions ASSIGNED, session 3 có 2 team
--  REQ-004 (id=4): ASSIGNING   — session 1 Assigning, session 2 AssignmentRejected
--  REQ-005 (id=5): APPROVED    — sessions Approved, TL chưa phân công
--  REQ-006 (id=6): ASSIGNING   — 1 session ONGOING (đang diễn ra vào ngày mốc 08/05)
--  REQ-007 (id=7): PENDING     — Bị Reject Lần 1+2 → PC sửa → Pending lại
--  REQ-008 (id=8): PENDING     — Vừa tạo, chưa duyệt
--  REQ-009 (id=9): COMPLETED   — Mix: 2 sessions COMPLETED + 1 session CANCELLED
--
--  BORROWING CASES:
--  BOR-001: RETURNED (VR Meta Quest 3 da tra)
--  BOR-002: BORROWED (Frog Can Talk dang muon, chua den han)
--  BOR-003: OVERDUE  (UKit qua han + bao LOST)
--  BOR-004: RETURNED nhung 1 item DAMAGED (Tay robot danh co bi hong)
-- =========================================================

-- =========================
-- TRUNCATE ALL (reset sạch trước khi insert)
-- =========================
TRUNCATE TABLE
  audit_logs, notifications,
  contributions, expenses, transactions, wallets,
  task_reports, contracts, attachments,
  attendance, assignments, team_sessions, sessions, requests,
  equipment_borrowings, equipment_reservations, borrowings, reservations, equipment, categories,
  event_session_skills, event_session_topics, event_sessions,
  subject_sessions, events,
  subject_skills, course_subjects, subjects, courses,
  member_skills, team_topics, members, teams, skills, topics,
  auth_sessions, user_devices, users, roles
RESTART IDENTITY CASCADE;

-- =========================
-- A) ROLES
-- =========================
INSERT INTO roles (role_name) VALUES
  ('manager'),             -- role_id=1  (user role)
  ('team leader'),         -- role_id=2  (user role)
  ('program coordinator'), -- role_id=3  (user role)
  ('teacher'),             -- role_id=4  (member role)
  ('ta'),                  -- role_id=5  (member role)
  ('equipment supervisor');   -- role_id=6  (user role)

-- =========================
-- B) USERS
-- user_id=1  : manager
-- user_id=2  : equipment supervisor 1 (Tran Quoc Bao)
-- user_id=3  : equipment supervisor 2 (Nguyen Lan Anh)
-- user_id=4  : PC1 (Nguyen Thi Hoa)
-- user_id=5  : PC2 (Tran Minh Duc)
-- user_id=6  : TL Team AI Education (Le Anh Khoa)
-- user_id=7  : TL Team Data & IoT Innovation (Pham Thi Ngoc)
-- user_id=8..15  : Teaching staff
-- user_id=16..25 : TA staff
-- NOTE:
--   - users.role_id dung du 6 role he thong theo bang roles
--   - chi user co user role = teacher/ta moi co members.role_id tuong ung
--   - members.role_id cho phep NULL voi manager / program coordinator / equipment supervisor / team leader
INSERT INTO users (email, password_hash, is_active, role_id) VALUES
  ('manager@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 1),
  ('equipspr1@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 6),
  ('equipspr2@fpt.edu.vn',      '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 6),
  ('pc1@fpt.edu.vn',            '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 3),
  ('pc2@fpt.edu.vn',            '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 3),
  ('tl.ai@fpt.edu.vn',          '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 2),
  ('hauhnse183392@fpt.edu.vn',     '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 2),
  ('teacher.ai1@fpt.edu.vn',    '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),
  ('teacher.ai2@fpt.edu.vn',    '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),
  ('teacher.ai3@fpt.edu.vn',    '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),
  ('teacher.ai4@fpt.edu.vn',    '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),
  ('teacher.iot1@fpt.edu.vn',   '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),
  ('teacher.iot2@fpt.edu.vn',   '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),
  ('teacher.iot3@fpt.edu.vn',   '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),
  ('teacher.iot4@fpt.edu.vn',   '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 4),
  ('ta.ai1@fpt.edu.vn',         '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('ta.ai2@fpt.edu.vn',         '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('ta.ai3@fpt.edu.vn',         '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('ta.ai4@fpt.edu.vn',         '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('ta.ai5@fpt.edu.vn',         '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('phuongmtse183227@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('khoatdse183308@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('ta.iot3@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('nhannbse183358@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5),
  ('tinptse183485@fpt.edu.vn',        '$2a$11$PM6vMx/fzfKPtvIvHgFgQucrNNhWI4NDZx0WT82IPfAUsYzN3arxe', true, 5);

-- =========================
-- C) TEAMS
INSERT INTO teams (team_name) VALUES
  ('Team AI Education'),         -- team_id=1
  ('Team Data & IoT Innovation');-- team_id=2

-- =========================
-- D) MEMBERS
-- member.role_id:
--   - NULL cho manager / equipment supervisor / program coordinator
--   - 4 = teacher => team_id phai NULL
--   - 5 = ta; users.role_id = 2 (team leader) duoc map ve members.role_id = 5 theo yeu cau
INSERT INTO members (user_id, email, role_id, team_id, avatar_url, full_name, phone, address, cin, bank_code, bank_name, tax_number) VALUES
  (1,  'manager@fpt.edu.vn',      NULL, NULL, 'https://res.cloudinary.com/dx3fdlq2p/image/upload/v1777993299/phuonglhk_t1m0lk.jpg', 'Lâm Hữu Khánh Phương', '0901000001', '1 Le Duan, Q1, TP.HCM',            '079201000001', '104567890123',  'Vietcombank', 82011100123),
  (2,  'equipspr1@fpt.edu.vn',    NULL, NULL, 'https://tudienwiki.com/wp-content/uploads/2015/12/Son-Tung-MTP1.jpg', 'Tran Quoc Bao',   '0901000002', '5 Nguyen Hue, Q1, TP.HCM',         '079201000002', '104567890124',  'Vietcombank', 82011100125),
  (3,  'equipspr2@fpt.edu.vn',    NULL, NULL, 'https://tudienwiki.com/wp-content/uploads/2015/12/Son-Tung-MTP1.jpg', 'Nguyen Lan Anh',  '0901000003', '10 Dong Khoi, Q1, TP.HCM',         '079201000003', '19036789012345', 'Techcombank', 82011100127),
  (4,  'pc1@fpt.edu.vn',          NULL, NULL, 'https://tudienwiki.com/wp-content/uploads/2015/12/Son-Tung-MTP1.jpg', 'Nguyen Thi Hoa',  '0901111003', '56 Tran Hung Dao, Q1, TP.HCM',     '079201010003', '104567890125',  'Vietcombank', 82011100128),
  (5,  'pc2@fpt.edu.vn',          NULL, NULL, 'https://tudienwiki.com/wp-content/uploads/2015/12/Son-Tung-MTP1.jpg', 'Tran Minh Duc',   '0901111004', '78 Dinh Tien Hoang, BT, TP.HCM',   '079201010004', '271234567890',  'ACB',         82011100124),
  (6,  'tl.ai@fpt.edu.vn',        5,    1,    'https://tudienwiki.com/wp-content/uploads/2015/12/Son-Tung-MTP1.jpg', 'Le Anh Khoa',     '0901111001', '12 Nguyen Van Cu, Q5, TP.HCM',     '079201010001', '104567890126',  'Vietcombank', 92011100112),
  (7,  'hauhnse183392@fpt.edu.vn',   5,    2,    'https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776953518/Hau_1_v0oagk.jpg', 'Huỳnh Ngọc Hậu',   '0901111002', '34 Ly Thuong Kiet, Q10, TP.HCM',   '079201010002', '19036789012346', 'Techcombank', 14011100156),

  (8,  'teacher.ai1@fpt.edu.vn',   4,   NULL, 'https://tudienwiki.com/wp-content/uploads/2015/12/Son-Tung-MTP1.jpg', 'Vu Hoang Long',   '0901111005', '90 Cach Mang Thang 8, Q3, TP.HCM', '079201010005', '970422123456',  'MB Bank',     '8201110001'),
  (9,  'teacher.ai2@fpt.edu.vn',   4,   NULL, 'https://tudienwiki.com/wp-content/uploads/2015/12/Son-Tung-MTP1.jpg', 'Dang Thi Mai',    '0901111006', '11 Hoang Dieu, Q4, TP.HCM',        '079201010006', '581234567890',  'BIDV',        '8201110002'),
  (10, 'teacher.ai3@fpt.edu.vn',   4,   NULL, 'https://tudienwiki.com/wp-content/uploads/2015/12/Son-Tung-MTP1.jpg', 'Bui Van Hung',    '0901111007', '22 Phan Dang Luu, BT, TP.HCM',     '079201010007', '104567890127',  'Vietcombank', '8201110003'),
  (11, 'teacher.ai4@fpt.edu.vn',   4,   NULL, 'https://tudienwiki.com/wp-content/uploads/2015/12/Son-Tung-MTP1.jpg', 'Ngo Thi Lan',     '0901111008', '33 Truong Chinh, Tan Binh, TP.HCM','079201010008', '19036789012347', 'Techcombank', '8201110004'),
  (12, 'teacher.iot1@fpt.edu.vn',  4,   NULL, 'https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776953752/NguyenTheHoang_ieyaor.jpg', 'Nguyễn Thế Hoàng',   '0901111009', '44 Le Van Sy, Q3, TP.HCM',         '079201010009', '271234567891',  'ACB',         '8201110005'),
  (13, 'teacher.iot2@fpt.edu.vn',  4,   NULL, 'https://photo-zmp3.zadn.vn/avatars/a/d/f/8/adf88c50c6c1b87a24063a6541a14849.jpg', 'Hoang Thi Yen', '0901111010', '55 Nguyen Dinh Chieu, Q3, TP.HCM', '079201010010', '104567890128',  'Vietcombank', '8201110006'),
  (14, 'teacher.iot3@fpt.edu.vn',  4,   NULL, 'https://photo-zmp3.zadn.vn/avatars/a/d/f/8/adf88c50c6c1b87a24063a6541a14849.jpg', 'Ly Minh Tuan',  '0901111011', '66 Vo Van Tan, Q3, TP.HCM',        '079201010011', '970422123457',  'MB Bank',     '8201110007'),
  (15, 'teacher.iot4@fpt.edu.vn',  4,   NULL, 'https://photo-zmp3.zadn.vn/avatars/a/d/f/8/adf88c50c6c1b87a24063a6541a14849.jpg', 'Cao Thi Diem',  '0901111012', '77 No Trang Long, BT, TP.HCM',     '079201010012', '19036789012348', 'Techcombank', '8201110008'),

  (16, 'ta.ai1@fpt.edu.vn',       5,    1,    'https://photo-zmp3.zadn.vn/avatars/a/d/f/8/adf88c50c6c1b87a24063a6541a14849.jpg', 'Phan Van An',     '0901111013', '88 Dinh Bo Linh, BT, TP.HCM',      '079201010013', '104567890129',  'Vietcombank', 8201110542),
  (17, 'ta.ai2@fpt.edu.vn',       5,    1,    'https://photo-zmp3.zadn.vn/avatars/a/d/f/8/adf88c50c6c1b87a24063a6541a14849.jpg', 'Dinh Thi Bich',   '0901111014', '99 Bach Dang, Binh Thanh, TP.HCM', '079201010014', '271234567892',  'ACB',         8201110576),
  (18, 'ta.ai3@fpt.edu.vn',       5,    1,    'https://photo-zmp3.zadn.vn/avatars/a/d/f/8/adf88c50c6c1b87a24063a6541a14849.jpg', 'To Minh Cuong',   '0901111015', '10 Xo Viet Nghe Tinh, BT, TP.HCM', '079201010015', '581234567891',  'BIDV',        8201110543),
  (19, 'ta.ai4@fpt.edu.vn',       5,    1,    'https://photo-zmp3.zadn.vn/avatars/a/d/f/8/adf88c50c6c1b87a24063a6541a14849.jpg', 'Nguyen Thi Dung', '0901111016', '21 Phan Van Tri, GV, TP.HCM',      '079201010016', '104567890130',  'Vietcombank', 8201110546),
  (20, 'ta.ai5@fpt.edu.vn',       5,    1,    'https://photo-zmp3.zadn.vn/avatars/a/d/f/8/adf88c50c6c1b87a24063a6541a14849.jpg', 'Luu Van Em',      '0901111017', '32 Le Quang Dinh, BT, TP.HCM',     '079201010017', '19036789012349', 'Techcombank', 8201110549),
  (21, 'phuongmtse183227@fpt.edu.vn',      5,    2,    'https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776952939/ph%C6%B0%C6%A1ng_dqakm4.jpg', 'Mai Trúc Phương',  '0901111018', '43 Nguyen Xi, BT, TP.HCM',         '079201010018', '970422123458',  'MB Bank',     8201110512),
  (22, 'khoatdse183308@fpt.edu.vn',      5,    2,    'https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776952939/Khoa_g3cybd.jpg', 'Trương Đình Khoa',  '0901111019', '54 Bui Dinh Tuy, BT, TP.HCM',      '079201010019', '104567890131',  'Vietcombank', 8201110578),
  (23, 'ta.iot3@fpt.edu.vn',      5,    2,    'https://res.cloudinary.com/dx3fdlq2p/image/upload/v1777993517/nguyen_jzrnkd.jpg', 'Trần Trung Nguyên',    '0901111020', '65 Chu Van An, BT, TP.HCM',        '079201010020', '271234567893',  'ACB',8201110579),
  (24, 'nhannbse183358@fpt.edu.vn',      5,    2,    'https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776953861/Nh%C3%A2n_sknxnh.jpg', 'Nguyễn Bá Nhân',    '0901111021', '76 Ung Van Khiem, BT, TP.HCM',     '079201010021', '19036789012350', 'Techcombank', 8201110522),
  (25, 'tinptse183485@fpt.edu.vn',      5,    2,    'https://res.cloudinary.com/dx3fdlq2p/image/upload/v1777003709/T_uumab3.jpg', 'Phạm Trung Tín',      '0901111022', '87 Pham Van Dong, GV, TP.HCM',     '079201010022', '104567890132',  'Vietcombank', 8201110576);

UPDATE teams SET leader_member_id = 6 WHERE team_id = 1;
UPDATE teams SET leader_member_id = 7 WHERE team_id = 2;

-- =========================
-- E) TOPICS
INSERT INTO topics (topic_name, description, is_active) VALUES
  ('AI trong giáo dục',                  'Ung dung AI trong giang day, tao hoc lieu va thiet ke hoat dong hoc tap.', true),
  ('Machine Learning trực quan',         'Lam quen voi machine learning qua cac cong cu truc quan nhu Teachable Machine.', true),
  ('Phân tích dữ liệu',                  'Thu thap, lam sach, phan tich va trinh bay du lieu trong hoc tap va du an.', true),
  ('Phát triển ứng dụng AI',             'Xay dung ung dung va nguyen mau san pham co tich hop tinh nang AI.', true),
  ('IoT và lập trình STEM',              'Lap trinh micro:bit, cam bien, dieu khien va to chuc hoat dong STEM thuc hanh.', true),
  ('Hướng nghiệp và tư vấn tuyển sinh công nghệ', 'Noi dung dinh huong nghe nghiep, gioi thieu nganh hoc va tu van tuyen sinh khoi cong nghe.', true),
  ('Robot, drone và trình diễn công nghệ', 'To chuc demo robot, drone, thiet bi thong minh va cac khu trai nghiem cong nghe.', true);

-- =========================
-- F) SKILLS
INSERT INTO skills (skill_name, description, is_active) VALUES
  ('Ứng dụng AI trong giảng dạy',            'Su dung cong cu AI de ho tro day hoc, tao hoc lieu va thiet ke bai hoc.', true),
  ('Thiết kế hoạt động học với AI',          'Thiet ke bai tap, rubric va hoat dong lop hoc co ung dung AI.', true),
  ('Teachable Machine & ML trực quan',       'Huong dan hoc vien huan luyen mo hinh AI truc quan voi hinh anh, am thanh va cu chi.', true),
  ('Thu thập và làm sạch dữ liệu',           'Nhap lieu, lam sach du lieu va chuan bi du lieu cho phan tich.', true),
  ('Trực quan hóa dữ liệu',                  'Xay dung bieu do, dashboard va trinh bay insight tu du lieu.', true),
  ('Thiết kế ứng dụng AI',                   'Xac dinh bai toan, thiet ke tinh nang va luong xu ly cho ung dung co AI.', true),
  ('Thiết kế giao diện & nguyên mẫu app',    'Xay dung giao dien, wireframe va nguyen mau co ban cho ung dung hoc tap.', true),
  ('Lập trình Microbit cơ bản',              'Lap trinh micro:bit bang block/Python va dieu khien thiet bi co ban.', true),
  ('Cảm biến, IoT & STEM kit',               'Ket noi cam bien, doc du lieu va to chuc bai hoc STEM voi bo kit.', true),
  ('Tư vấn tuyển sinh công nghệ',            'Tu van nganh hoc, lo trinh hoc tap va co hoi nghe nghiep khoi cong nghe.', true),
  ('Tổ chức lớp học trải nghiệm STEM',       'Dieu phoi lop hoc, huong dan trai nghiem va quan ly hoat dong thuc hanh.', true),
  ('Demo robot, drone & thiết bị công nghệ', 'Trinh bay, demo va huong dan trai nghiem voi robot, drone va thiet bi cong nghe.', true);

-- =========================
-- G) MEMBER_SKILLS
INSERT INTO member_skills (member_id, skill_id, is_active) VALUES
  (6,  1, true),(6,  2, true),(6, 10, true),(6, 11, true),(6, 12, true),
  (7,  5, true),(7,  8, true),(7,  9, true),(7, 11, true),(7, 12, true),
  (8,  1, true),(8,  2, true),(8,  3, true),(8, 11, true),
  (9,  1, true),(9,  2, true),(9,  3, true),(9, 12, true),
  (10, 4, true),(10, 5, true),(10, 11, true),
  (11, 6, true),(11, 7, true),(11, 10, true),(11, 11, true),
  (12, 8, true),(12, 9, true),(12, 11, true),(12, 12, true),
  (13, 4, true),(13, 5, true),(13, 10, true),(13, 11, true),
  (14, 8, true),(14, 9, true),(14, 11, true),(14, 12, true),
  (15, 1, true),(15,  6, true),(15, 10, true),(15, 12, true),
  (16, 2, true),(16,  3, true),(16, 11, true),
  (17, 1, true),(17, 10, true),(17, 11, true),
  (18, 5, true),(18,  8, true),(18, 11, true),
  (19, 6, true),(19,  9, true),(19, 11, true),
  (20, 2, true),(20, 12, true),(20, 11, true),
  (21, 8, true),(21,  9, true),(21, 11, true),
  (22, 4, true),(22, 10, true),(22, 11, true),
  (23, 3, true),(23, 12, true),(23, 11, true),
  (24, 8, true),(24, 12, true),(24, 11, true),
  (25, 1, true),(25, 10, true),(25, 12, true);

-- =========================
-- H) TEAM_TOPICS
INSERT INTO team_topics (team_id, topic_id, is_active) VALUES
  (1,1,true),(1,2,true),(1,4,true),(1,6,true),(1,7,true),
  (2,3,true),(2,5,true),(2,6,true),(2,7,true);

-- =========================
-- I) COURSES
INSERT INTO courses (course_code, course_name, description, is_active) VALUES
  ('CRS-AI-FOUNDATION',   'Nen tang AI & Du lieu',             'Lo trinh tong hop ve AI, Teachable Machine va phan tich du lieu trong giao duc.', true),
  ('CRS-AI-APPLICATION',  'Ung dung AI & Robot thong minh',    'Lo trinh thuc hanh ve AI App Builder va FPTU AI For Highschool.', true),
  ('CRS-IOT-STEM',        'IoT & STEM thuc hanh',             'Lo trinh Micro:bit online va offline, ket hop bo kit STEM va thuc hanh cam bien.', true);

-- =========================
-- J) SUBJECTS
INSERT INTO subjects (subject_code, subject_name, is_active, description, topic_id) VALUES
  ('SUB-AI-01','AI First: Ứng dụng trí tuệ nhân tạo trong giảng dạy', true,'Mon hoc nen tang giup giao vien va tro giang ung dung AI vao day hoc, tao hoc lieu va to chuc lop hoc.', 1),
  ('SUB-AI-02','Teachable Machine - Khai Phá Sức Mạnh AI', true,'Mon hoc huan luyen mo hinh AI truc quan bang Teachable Machine voi cac vi du gan gui.', 2),
  ('SUB-AI-03','Phân Tích và Trực Quan Hóa Dữ Liệu', true,'Mon hoc giup hoc vien thu thap, lam sach, phan tich va trinh bay du lieu truc quan.', 3),
  ('SUB-AI-04','AI App Builder - Xây dựng ứng dụng điện thoại di động với AI', true,'Mon hoc thiet ke va xay dung AI app tren mobile bang cong cu no-code/low-code.', 4),
  ('SUB-IOT-01','Micro:bit - Khám Phá Thế Giới IoT (Online)', true,'Lo trinh online lam quen micro:bit, lap trinh co ban va ket noi IoT.', 5),
  ('SUB-IOT-02','Micro:bit - Khám Phá Thế Giới IoT (Offline)', true,'Lo trinh offline co bo KIT STEM va thuc hanh truc tiep voi micro:bit va cam bien.', 5),
  ('SUB-AI-05','FPTU AI For Highschool', true,'Mon hoc dinh huong AI phan tang cho hoc sinh THPT, ket hop ly thuyet, thuc hanh va mini project.', 6);

-- =========================
-- K) COURSE_SUBJECTS
INSERT INTO course_subjects (course_id, subject_id, is_active) VALUES
  (1,1,true),(1,2,true),(1,3,true),
  (2,4,true),(2,7,true),
  (3,5,true),(3,6,true);

-- =========================
-- L) SUBJECT_SKILLS
INSERT INTO subject_skills (subject_id, skill_id, is_active) VALUES
  (1,1,true),(1,2,true),(1,11,true),
  (2,2,true),(2,3,true),(2,11,true),
  (3,4,true),(3,5,true),(3,11,true),
  (4,6,true),(4,7,true),(4,11,true),
  (5,8,true),(5,9,true),(5,11,true),
  (6,8,true),(6,9,true),(6,11,true),
  (7,1,true),(7,3,true),(7,10,true);

-- =========================
-- M) EVENTS
-- =========================
INSERT INTO events (event_code, event_name, is_active, description) VALUES
  ('EVT-TECHDAY-2026',  'Ngày hội trải nghiệm công nghệ 2026', true,'Ngay hoi trai nghiem cong nghe voi cac khu demo robot, drone, VR va lop hoc thu danh cho hoc sinh.'),
  ('EVT-STEMDAY-2026',  'Ngày hội STEM sáng tạo 2026',         true,'Ngay hoi STEM ket hop workshop, thuc hanh bo kit, in 3D va trinh dien san pham sang tao.'),
  ('EVT-ADMISSION-2026','Ngày hội tư vấn tuyển sinh công nghệ 2026', true,'Su kien gioi thieu nganh hoc cong nghe, trai nghiem mon hoc mau va tu van tuyen sinh 1-1.');

-- =========================
-- N) SUBJECT_SESSIONS
INSERT INTO subject_sessions (title, description, subject_id, duration, session_no) VALUES
  -- 1) AI First
  ('Buổi 1', 'Tong quan ve AI trong giao duc, cac tinh huong ung dung AI de chuan bi bai giang va hoc lieu.', 1, '2 hours', 1),
  ('Buổi 2', 'Thuc hanh tao prompt, thiet ke hoat dong hoc va su dung AI de ho tro danh gia hoc sinh.', 1, '2 hours', 2),
  ('Buổi 3', 'Xay dung mini lesson plan tich hop AI va chia se case study trong lop hoc.', 1, '2 hours', 3),

  -- 2) Teachable Machine
  ('Buổi 1', 'Gioi thieu Teachable Machine, du lieu dau vao va quy trinh huan luyen mo hinh co ban.', 2, '2 hours', 1),
  ('Buổi 2', 'Thu thap du lieu mau, huan luyen mo hinh nhan dien hinh anh va kiem thu ket qua.', 2, '2 hours', 2),
  ('Buổi 3', 'Mo rong sang am thanh/cu chi, doc hieu do chinh xac va toi uu bo du lieu huan luyen.', 2, '2 hours', 3),
  ('Buổi 4', 'Xay dung mini project voi Teachable Machine va trinh bay san pham cuoi buoi.', 2, '2 hours', 4),

  -- 3) Data Analysis & Visualization
  ('Buổi 1', 'Thu thap, to chuc va lam sach du lieu bang cac bang bieu co ban.', 3, '2 hours', 1),
  ('Buổi 2', 'Phan tich du lieu, tim insight va su dung cong thuc/ham thong dung.', 3, '2 hours', 2),
  ('Buổi 3', 'Thiet ke bieu do va dashboard don gian de trinh bay ket qua.', 3, '2 hours', 3),
  ('Buổi 4', 'Case study giao duc: doc du lieu, rut ra ket luan va de xuat hanh dong.', 3, '2 hours', 4),

  -- 4) AI App Builder
  ('Buổi 1', 'Tong quan AI App Builder, xac dinh bai toan va len y tuong ung dung.', 4, '2 hours', 1),
  ('Buổi 2', 'Thiet ke giao dien va luong xu ly cho ung dung di dong co AI.', 4, '2 hours', 2),
  ('Buổi 3', 'Tich hop tinh nang AI, kiem thu va dieu chinh trai nghiem nguoi dung.', 4, '2 hours', 3),
  ('Buổi 4', 'Hoan thien mini app, demo va nhan xet san pham.', 4, '2 hours', 4),

  -- 5) Micro:bit Online
  ('Buổi 1', 'Lam quen micro:bit, giao dien lap trinh va cac khoi lenh co ban.', 5, '2 hours', 1),
  ('Buổi 2', 'Lap trinh micro:bit doc du lieu tu cam bien va xu ly su kien.', 5, '2 hours', 2),
  ('Buổi 3', 'Ket noi y tuong IoT, mo phong du an nho voi micro:bit.', 5, '2 hours', 3),

  -- 6) Micro:bit Offline
  ('Buổi 1 (Lễ trao KIT STEM)', 'Gioi thieu khoa hoc, le trao kit STEM va huong dan lam quen bo thiet bi micro:bit.', 6, '2 hours 30 minutes', 1),
  ('Buổi 2', 'Thuc hanh lap trinh, ket noi cam bien va hoan thanh du an micro:bit co ban.', 6, '3 hours', 2),

  -- 7) FPTU AI For Highschool (ONE SUBJECT)
  ('L1 - Buổi 1', 'Level 1 - lam quen voi AI, kha nang va gioi han cua AI trong hoc tap.', 7, '2 hours', 1),
  ('L1 - Buổi 2', 'Level 1 - thuc hanh cong cu AI co ban va nhan dien tinh huong su dung an toan.', 7, '2 hours', 2),
  ('L1 - Buổi 3', 'Level 1 - mini activity tong ket theo nhom.', 7, '2 hours', 3),

  ('L2 - Buổi 1', 'Level 2 - du lieu la gi, vi sao du lieu quan trong voi AI.', 7, '2 hours', 4),
  ('L2 - Buổi 2', 'Level 2 - goc nhin ve machine learning qua vi du truc quan.', 7, '2 hours', 5),
  ('L2 - Buổi 3', 'Level 2 - thuc hanh mo hinh AI don gian.', 7, '2 hours', 6),

  ('L3 - Buổi 1', 'Level 3 - image classification voi cong cu thuc hanh.', 7, '2 hours', 7),
  ('L3 - Buổi 2', 'Level 3 - kiem thu mo hinh va doc hieu ket qua.', 7, '2 hours', 8),
  ('L3 - Buổi 3', 'Level 3 - mini project nhan dien hinh anh.', 7, '2 hours', 9),

  ('L4 - Buổi 1', 'Level 4 - phan tich du lieu co ban cho hoc sinh THPT.', 7, '2 hours', 10),
  ('L4 - Buổi 2', 'Level 4 - truc quan hoa du lieu va trinh bay insight.', 7, '2 hours', 11),
  ('L4 - Buổi 3', 'Level 4 - ung dung du lieu de giai bai toan thuc te.', 7, '2 hours', 12),

  ('L5 - Buổi 1', 'Level 5 - tong quan ve AI app va cach xay dung luong trai nghiem.', 7, '2 hours', 13),
  ('L5 - Buổi 2', 'Level 5 - tao ung dung nho co tich hop AI.', 7, '2 hours', 14),
  ('L5 - Buổi 3', 'Level 5 - kiem thu va hoan thien san pham.', 7, '2 hours', 15),

  ('L6 - Buổi 1', 'Level 6 - tu duy du an, tong hop kien thuc va dinh huong phat trien tiep.', 7, '2 hours', 16),
  ('L6 - Buổi 2', 'Level 6 - bao cao san pham cuoi ky va phan bien.', 7, '2 hours', 17);

-- =========================
-- O) EVENT_SESSIONS
-- =========================
INSERT INTO event_sessions (title, description, event_id, duration, session_no) VALUES
  ('Tech Day - Khai mạc & demo robot',           'Khai mac su kien va trinh dien cac robot giao duc, robot humanoid va tay robot tuong tac.', 1, '1 hour 30 minutes', 1),
  ('Tech Day - Trải nghiệm drone, VR',           'Khach tham du trai nghiem drone lap trinh, soccer drone va khong gian VR Meta Quest 3.', 1, '2 hours', 2),
  ('Tech Day - Lớp học thử AI & Microbit',       'To chuc cac lop hoc thu ngan ve AI, Teachable Machine va Microbit cho hoc sinh.', 1, '2 hours', 3),
  ('STEM Day - Trình diễn robot và drone',       'Trinh dien mBot2, Alpha Mini, Yanshee, tay robot danh co va cac bai demo drone cong nghe.', 2, '2 hours', 1),
  ('STEM Day - Workshop trải nghiệm STEM',       'Workshop trai nghiem lap trinh micro:bit, bo kit STEM, cam bien va mo hinh tuong tac.', 2, '2 hours 30 minutes', 2),
  ('STEM Day - Showcase in 3D & sản phẩm học sinh', 'Trung bay may in 3D, mo hinh in mau va san pham STEM/AI do hoc sinh thuc hien.', 2, '2 hours', 3),
  ('Admission Day - Giới thiệu ngành công nghệ', 'Gioi thieu chuong trinh hoc, nganh hoc cong nghe va lo trinh phat trien nang luc cho hoc sinh.', 3, '1 hour 30 minutes', 1),
  ('Admission Day - Trải nghiệm lớp học công nghệ', 'Hoc sinh tham gia trai nghiem lop hoc mau ve AI App Builder, du lieu va robot giao duc.', 3, '2 hours', 2),
  ('Admission Day - Tư vấn tuyển sinh 1-1',      'Khu tu van 1-1 giai dap ve nganh hoc, hoc bong, co hoi nghe nghiep va dinh huong phu huynh-hoc sinh.', 3, '2 hours', 3);

INSERT INTO event_session_topics (event_session_id, topic_id, is_active) VALUES
  (1,7,true),(2,7,true),(3,1,true),(3,5,true),
  (4,7,true),(5,5,true),(6,3,true),
  (7,6,true),(8,4,true),(8,7,true),(9,6,true);

INSERT INTO event_session_skills (event_session_id, skill_id, is_active) VALUES
  (1,12,true),(2,12,true),(3,1,true),(3,8,true),
  (4,12,true),(5,9,true),(5,11,true),(6,5,true),
  (7,10,true),(8,6,true),(8,12,true),(9,10,true);

-- =========================
-- P) CATEGORIES & EQUIPMENT
-- equipment status: 1=AVAILABLE, 2=BORROWED, 3=DAMAGED, 4=LOST, 5=UNAVAILABLE
-- eq_id: 1=Robot Yanshee, 2=VR Meta Quest 3, 3=Robot Alpha 1S, 4=Robot Alpha Mini, 5=Robot trống tích hợp AI
--        6=mBot2 - Makeblock, 7=Máy in 3D, 8=Drone lập trình, 9=Frog Can Talk
--        10=Soccer Drone, 11=Tay robot đánh cờ, 12=Stemifi Strawbee, 13=UKit, 14=Ottobit
-- =========================
INSERT INTO categories (category_id, category_name, description) VALUES
(1, 'Robot giáo dục', 'Các loại robot phục vụ giảng dạy và trình diễn công nghệ'),
(2, 'Thiết bị thực tế ảo (VR/AR)', 'Thiết bị thực tế ảo hỗ trợ trải nghiệm học tập'),
(3, 'Drone & điều khiển bay', 'Thiết bị bay và mô hình điều khiển drone'),
(4, 'Công nghệ in 3D', 'Thiết bị in 3D phục vụ thiết kế và chế tạo'),
(5, 'Nền tảng & bộ kit STEM', 'Các nền tảng và bộ kit hỗ trợ học tập STEM');

INSERT INTO equipment (category_id, sponsored_by, equipment_name, equipment_code, handover_minute, status, description, img_link) VALUES
(1,'FPTU','Robot Yanshee','EQ-002','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Robot humanoid giáo dục tích hợp AI','https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776267912/UBTECH-Yanshee_jt9tdp.jpg'),
(2,'FPTU','VR Meta Quest 3','EQ-003','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Thiết bị VR trải nghiệm hệ mặt trời','https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776268216/IMG_1372_zc6bek.jpg'),
(1,'FPTU','Robot Alpha 1S','EQ-004','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Robot học lập trình và AI','https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776273128/IMG_1394_1_og23tq.jpg'),
(1,'FPTU','Robot Alpha Mini','EQ-005','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Robot học lập trình IoT và AI','https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776268216/IMG_1549_q4inw9.jpg'),
(1,'FPTU','Robot trống tích hợp AI','EQ-006','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Robot tích hợp AI trình diễn','https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776268214/99e05347-42ae-47a4-92a7-69fa78b0d339_nr0uhd.jpg'),
(1,'FPTU','mBot2 - Makeblock','EQ-007','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Robot STEM cho học sinh','https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776273253/IMG_1577_1_qbzew3.jpg'),
(4,'FPTU','Máy in 3D','EQ-008','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Thiết bị in mô hình 3D','https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776268213/20250925_131111_pbpqj3.jpg'),
(3,'FPTU','Drone lập trình','EQ-009','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Drone học lập trình và cảm biến','https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776273287/IMG_2296_1_ht9opc.png'),
(5,'FPTU','Frog Can Talk','EQ-010','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Thiết bị STEM tương tác âm thanh','https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776273403/IMG_2313_1_ekgsxm.png'),
(3,'FPTU','Soccer Drone','EQ-011','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Drone mô phỏng thi đấu bóng đá','https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776268214/dronesoccer2_rpznwf.webp'),
(1,'FPTU','Tay robot đánh cờ','EQ-012','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Robot chơi cờ bằng AI',NULL),
(5,'FPTU','Stemifi Strawbee','EQ-013','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Nền tảng STEM mô phỏng 3D','https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776273572/Untitled-1_1_1_svb9eu.png'),
(5,'FPTU','UKit','EQ-014','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Bộ kit robot lắp ráp','https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776268214/images_mpokfe.jpg'),
(5,'FPTU','Ottobit','EQ-015','https://cdn.thuvienphapluat.vn/uploads/khoinghiep/2025/10/27/ban-giao.png',1,'Nền tảng STEM lập trình đa ngôn ngữ','https://res.cloudinary.com/dx3fdlq2p/image/upload/v1776268215/z7217815033032_0a8bba0f47810992f3bafb5e8f9a15cf_f13psh.jpg');

-- NOTE:
-- EQ-001 (Planbook) has been removed completely.
-- Ensure no foreign key references exist before running this script.


-- =========================================================
-- Q) REQUESTS
-- Ngày tham chiếu mới: 08/05/2026
-- Phạm vi gần đây: 01/05/2026 ~ 15/05/2026
--
-- REQ-001 (id=1): COMPLETED   | PC1 | CRS-AI-FOUNDATION   | 3 sessions da hoan thanh
-- REQ-002 (id=2): CANCELLED   | PC2 | CRS-AI-FOUNDATION   | Da huy sau khi da phe duyet
-- REQ-003 (id=3): PUBLIC      | PC1 | CRS-AI-FOUNDATION   | 3 sessions da assign, sap/toi gan ngay dien ra
-- REQ-004 (id=4): ASSIGNING   | PC2 | CRS-AI-APPLICATION  | s1 dang phan cong TA, s2 tung reject TA
-- REQ-005 (id=5): APPROVED    | PC1 | CRS-IOT-STEM        | Da duyet, chua chot nhan su
-- REQ-006 (id=6): ASSIGNING   | PC2 | CRS-AI-FOUNDATION   | s1 ONGOING ngay 08/05, s2 ASSIGNED
-- REQ-007 (id=7): PENDING     | PC1 | CRS-AI-APPLICATION  | Reject 2 lan -> pending lai
-- REQ-008 (id=8): PENDING     | PC2 | EVENT               | Moi tao, chua duyet
-- REQ-009 (id=9): COMPLETED   | PC1 | CRS-AI-FOUNDATION   | 2 sessions completed + 1 cancelled

INSERT INTO requests (
  program_coordinator_id, subject_id, course_id, event_id,
  start_date, sessions_required, request_code, request_name,
  customer_name, note, reason, status,
  approved_at, approved_by_member_id,
  created_at, updated_at
) VALUES
  (4, 1, NULL, NULL, '2026-05-04', 3,
   'REQ-2026-001','AI First - THPT Le Quy Don','THPT Le Quy Don Q3',
   'Chuoi boi duong AI co ban cho giao vien va tro giang.',
   NULL, 6,
   '2026-05-02 09:00:00', 1,
   '2026-05-01 10:00:00', '2026-05-07 11:00:00'),

  (5, 3, NULL, NULL, '2026-05-04', 4,
   'REQ-2026-002','Data Viz - THPT Tran Dai Nghia','THPT Tran Dai Nghia',
   'Lop chuyen can bo mon muon hoc phan tich du lieu giao duc.',
   'Manager huy do truong yeu cau doi lich sang dot sau.', 7,
   '2026-05-03 10:00:00', 1,
   '2026-05-02 09:00:00', '2026-05-04 15:00:00'),

  (4, 2, NULL, NULL, '2026-05-08', 4,
   'REQ-2026-003','Teachable Machine - Minh Khai','THPT Nguyen Thi Minh Khai',
   'Hoc vien da co ky nang digital co ban, can hoc mo hinh AI truc quan.',
   NULL, 5,
   '2026-05-06 09:00:00', 1,
   '2026-05-05 14:00:00', '2026-05-07 10:00:00'),

  (5, 4, NULL, NULL, '2026-05-09', 4,
   'REQ-2026-004','AI App Builder - THPT Gia Dinh','THPT Gia Dinh',
   'Nhom hoc vien muon tu xay dung ung dung dien thoai co AI.',
   NULL, 4,
   '2026-05-06 14:00:00', 1,
   '2026-05-05 10:00:00', '2026-05-07 10:00:00'),

  (4, 6, NULL, NULL, '2026-05-12', 2,
   'REQ-2026-005','Microbit Offline - THCS Nguyen Du','THCS Nguyen Du',
   'Lop trai nghiem bo KIT STEM va micro:bit offline.',
   NULL, 3,
   '2026-05-07 09:00:00', 1,
   '2026-05-05 11:00:00', '2026-05-07 09:05:00'),

  (5, 1, NULL, NULL, '2026-05-08', 3,
   'REQ-2026-006','AI First - THPT Binh Thanh','THPT Binh Thanh',
   'Chuoi khai giang AI First cho giao vien va tro giang.',
   NULL, 4,
   '2026-05-07 09:00:00', 1,
   '2026-05-05 14:00:00', '2026-05-08 08:05:00'),

  (4, 7, NULL, NULL, '2026-05-12', 17,
   'REQ-2026-007','FPTU AI For Highschool','Truong Quoc Te BIS',
   '40 hoc sinh THPT; da dieu chinh lich va so luong TA sau 2 lan reject.',
   E'Lan 1: Trung lich noi bo.\nLan 2: So luong TA yeu cau vuot qua kha nang cung ung hien tai.',
   1,
   NULL, NULL,
   '2026-05-06 09:00:00', '2026-05-07 09:00:00'),

  (5, NULL, NULL, 1, '2026-05-10', 3,
   'REQ-2026-008','AI Education Day 2026','FSTEM Internal Event',
   'Su kien noi bo trinh dien cac san pham AI giao duc va micro:bit.',
   NULL, 1,
   NULL, NULL,
   '2026-05-07 08:30:00', '2026-05-07 08:30:00'),

  (4, 2, NULL, NULL, '2026-05-04', 4,
   'REQ-2026-009','Teachable Machine - Phan Dang Luu','THPT Phan Dang Luu',
   'Lop hoc vien da quen voi cong cu so, can hoc nhanh theo huong project.',
   NULL, 6,
   '2026-05-03 14:00:00', 1,
   '2026-05-02 14:00:00', '2026-05-07 16:00:00');

-- =========================================================
-- R) SESSIONS
INSERT INTO sessions (
  request_id, session_no, start_at, end_at,
  notes, status, subject_session_id, event_session_id,
  teachers_required, tas_required,
  location, is_online, created_at, updated_at
) VALUES
  -- REQ-001: AI First - 3 sessions COMPLETED
  (1,1,'2026-05-04 08:00:00','2026-05-04 10:00:00',
   'AI First buoi 1 - tong quan AI trong day hoc',9,
   1,NULL,1,1,'THPT Le Quy Don - Phong STEM 101',false,
   '2026-05-01 10:00:00','2026-05-04 10:05:00'),

  (1,2,'2026-05-05 08:00:00','2026-05-05 10:00:00',
   'AI First buoi 2 - prompt va thiet ke hoat dong hoc',9,
   2,NULL,1,1,'THPT Le Quy Don - Phong STEM 101',false,
   '2026-05-01 10:00:00','2026-05-05 10:05:00'),

  (1,3,'2026-05-07 08:00:00','2026-05-07 10:00:00',
   'AI First buoi 3 - mini lesson plan tich hop AI',9,
   3,NULL,1,1,'THPT Le Quy Don - Phong STEM 101',false,
   '2026-05-01 10:00:00','2026-05-06 10:05:00'),

  -- REQ-002: Data Viz - CANCELLED
  (2,1,'2026-05-04 08:00:00','2026-05-04 10:00:00',
   'Data Viz buoi 1 - thu thap va lam sach du lieu',7,
   8,NULL,1,1,'THPT Tran Dai Nghia - Phong Tin hoc',false,
   '2026-05-02 09:00:00','2026-05-04 15:00:00'),

  (2,2,'2026-05-05 08:00:00','2026-05-05 10:00:00',
   'Data Viz buoi 2 - phan tich va tim insight',7,
   9,NULL,1,1,'THPT Tran Dai Nghia - Phong Tin hoc',false,
   '2026-05-02 09:00:00','2026-05-04 15:00:00'),

  -- REQ-003: Teachable Machine - ASSIGNED
  (3,1,'2026-05-08 13:30:00','2026-05-08 15:30:00',
   'Teachable Machine buoi 1 - gioi thieu va du lieu dau vao',6,
   4,NULL,1,1,'THPT Nguyen Thi Minh Khai - Lab 203',false,
   '2026-05-05 14:00:00','2026-05-07 10:00:00'),

  (3,2,'2026-05-09 13:30:00','2026-05-09 15:30:00',
   'Teachable Machine buoi 2 - huan luyen mo hinh hinh anh',6,
   5,NULL,1,1,'THPT Nguyen Thi Minh Khai - Lab 203',false,
   '2026-05-05 14:00:00','2026-05-07 10:00:00'),

  (3,3,'2026-05-11 13:30:00','2026-05-11 15:30:00',
   'Teachable Machine buoi 3 - mo rong am thanh va mini project',6,
   6,NULL,2,2,'THPT Nguyen Thi Minh Khai - Lab 203',false,
   '2026-05-05 14:00:00','2026-05-07 10:00:00'),

  -- REQ-004: AI App Builder
  (4,1,'2026-05-09 08:00:00','2026-05-09 10:00:00',
   'AI App Builder buoi 1 - tong quan va len y tuong app',4,
   12,NULL,1,1,'THPT Gia Dinh - Phong Thuc hanh',false,
   '2026-05-05 10:00:00','2026-05-07 10:00:00'),

  (4,2,'2026-05-11 08:00:00','2026-05-11 10:00:00',
   'AI App Builder buoi 2 - thiet ke giao dien va luong xu ly',5,
   13,NULL,1,1,'THPT Gia Dinh - Phong Thuc hanh',false,
   '2026-05-05 10:00:00','2026-05-07 10:00:00'),

  -- REQ-005: Microbit Offline APPROVED
  (5,1,'2026-05-12 08:00:00','2026-05-12 10:30:00',
   'Microbit Offline buoi 1 - le trao KIT STEM',2,
   19,NULL,1,1,'THCS Nguyen Du - Phong Khoa hoc',false,
   '2026-05-05 11:00:00','2026-05-07 09:05:00'),

  (5,2,'2026-05-12 08:00:00','2026-05-12 11:00:00',
   'Microbit Offline buoi 2 - thuc hanh voi kit',2,
   20,NULL,1,1,'THCS Nguyen Du - Phong Khoa hoc',false,
   '2026-05-05 11:00:00','2026-05-07 09:05:00'),

  -- REQ-006: AI First - session 1 ONGOING on 08/05
  (6,1,'2026-05-08 08:00:00','2026-05-08 10:00:00',
   'AI First khai giang tai Binh Thanh - dang dien ra',8,
   1,NULL,1,1,'THPT Binh Thanh - Phong Tin hoc 101',false,
   '2026-05-05 14:00:00','2026-05-08 08:05:00'),

  (6,2,'2026-05-09 08:00:00','2026-05-09 10:00:00',
   'AI First buoi 2 - thuc hanh prompt va lesson plan',6,
   2,NULL,1,1,'THPT Binh Thanh - Phong Tin hoc 101',false,
   '2026-05-05 14:00:00','2026-05-07 10:00:00'),

  -- REQ-007: FPTU AI For Highschool - PENDING
  (7,1,'2026-05-12 08:00:00','2026-05-12 10:00:00',
   'FPTU AI For Highschool L1 - Buoi 1',1,
   21,NULL,1,3,'Truong Quoc Te BIS - Hall A',false,
   '2026-05-06 09:00:00','2026-05-07 09:00:00'),

  (7,2,'2026-05-14 08:00:00','2026-05-14 10:00:00',
   'FPTU AI For Highschool L1 - Buoi 2',1,
   22,NULL,1,3,'Truong Quoc Te BIS - Lab 1',false,
   '2026-05-06 09:00:00','2026-05-07 09:00:00'),

  (7,3,'2026-05-15 08:00:00','2026-05-15 10:00:00',
   'FPTU AI For Highschool L1 - Buoi 3',1,
   23,NULL,1,3,'Truong Quoc Te BIS - Lab 2',false,
   '2026-05-06 09:00:00','2026-05-07 09:00:00'),

  -- REQ-008: Event
  (8,1,'2026-05-10 07:00:00','2026-05-10 18:00:00',
   'Su kien AI Education Day 2026 ca ngay',1,
   NULL,1,2,2,'FSTEM HQ - San ngoai troi',false,
   '2026-05-07 08:30:00','2026-05-07 08:30:00'),

  -- REQ-009: Teachable Machine mix COMPLETED + CANCELLED
  (9,1,'2026-05-04 13:30:00','2026-05-04 15:30:00',
   'Teachable Machine buoi 2 - huan luyen mo hinh hinh anh',9,
   5,NULL,1,1,'THPT Phan Dang Luu - Lab STEM',false,
   '2026-05-02 14:00:00','2026-05-04 15:35:00'),

  (9,2,'2026-05-05 13:30:00','2026-05-05 15:30:00',
   'Teachable Machine buoi 3 - mo rong du lieu va toi uu mo hinh',9,
   6,NULL,1,1,'THPT Phan Dang Luu - Lab STEM',false,
   '2026-05-02 14:00:00','2026-05-05 15:35:00'),

  (9,3,'2026-05-07 13:30:00','2026-05-07 15:30:00',
   'Teachable Machine buoi 4 - mini project bi huy do truong co su kien rieng',7,
   7,NULL,1,1,'THPT Phan Dang Luu - Lab STEM',false,
   '2026-05-02 14:00:00','2026-05-07 10:00:00');


-- Bổ sung sessions để sessions_required khớp chính xác với tổng số buổi của subject/event đã chọn trong request.
-- Mapping sau khi sửa:
--   REQ-001 subject 1 = 3 sessions
--   REQ-002 subject 3 = 4 sessions
--   REQ-003 subject 2 = 4 sessions
--   REQ-004 subject 4 = 4 sessions
--   REQ-005 subject 6 = 2 sessions
--   REQ-006 subject 1 = 3 sessions
--   REQ-007 subject 7 = 17 sessions
--   REQ-008 event 1   = 3 sessions
--   REQ-009 subject 2 = 4 sessions
INSERT INTO sessions (
  request_id, session_no, start_at, end_at,
  notes, status, subject_session_id, event_session_id,
  teachers_required, tas_required,
  location, is_online, created_at, updated_at
) VALUES
  -- REQ-002: bổ sung đủ Subject 3 - Data Analysis & Visualization buổi 3-4
  (2,3,'2026-05-07 08:00:00','2026-05-07 10:00:00','Data Viz buoi 3 - thiet ke bieu do va dashboard',7,10,NULL,1,1,'THPT Tran Dai Nghia - Phong Tin hoc',false,'2026-05-02 09:00:00','2026-05-04 15:00:00'),
  (2,4,'2026-05-07 08:00:00','2026-05-07 10:00:00','Data Viz buoi 4 - case study giao duc',7,11,NULL,1,1,'THPT Tran Dai Nghia - Phong Tin hoc',false,'2026-05-02 09:00:00','2026-05-04 15:00:00'),

  -- REQ-003: bổ sung đủ Subject 2 - Teachable Machine buổi 4
  (3,4,'2026-05-12 13:30:00','2026-05-12 15:30:00','Teachable Machine buoi 4 - mini project va trinh bay',6,7,NULL,2,2,'THPT Nguyen Thi Minh Khai - Lab 203',false,'2026-05-05 14:00:00','2026-05-07 10:00:00'),

  -- REQ-004: bổ sung đủ Subject 4 - AI App Builder buổi 3-4
  (4,3,'2026-05-12 08:00:00','2026-05-12 10:00:00','AI App Builder buoi 3 - tich hop tinh nang AI',4,14,NULL,1,1,'THPT Gia Dinh - Phong Thuc hanh',false,'2026-05-05 10:00:00','2026-05-07 10:00:00'),
  (4,4,'2026-05-13 08:00:00','2026-05-13 10:00:00','AI App Builder buoi 4 - demo va nhan xet san pham',4,15,NULL,1,1,'THPT Gia Dinh - Phong Thuc hanh',false,'2026-05-05 10:00:00','2026-05-07 10:00:00'),

  -- REQ-006: bổ sung đủ Subject 1 - AI First buổi 3
  (6,3,'2026-05-11 08:00:00','2026-05-11 10:00:00','AI First buoi 3 - mini lesson plan tich hop AI',6,3,NULL,1,1,'THPT Binh Thanh - Phong Tin hoc 101',false,'2026-05-05 14:00:00','2026-05-07 10:00:00'),

  -- REQ-007: bổ sung đủ Subject 7 - FPTU AI For Highschool buổi 4-17
  (7,4,'2026-05-15 08:00:00','2026-05-15 10:00:00','FPTU AI For Highschool L2 - Buoi 1',1,24,NULL,1,3,'Truong Quoc Te BIS - Lab 1',false,'2026-05-06 09:00:00','2026-05-07 09:00:00'),
  (7,5,'2026-05-15 08:00:00','2026-05-15 10:00:00','FPTU AI For Highschool L2 - Buoi 2',1,25,NULL,1,3,'Truong Quoc Te BIS - Lab 1',false,'2026-05-06 09:00:00','2026-05-07 09:00:00'),
  (7,6,'2026-05-15 08:00:00','2026-05-15 10:00:00','FPTU AI For Highschool L2 - Buoi 3',1,26,NULL,1,3,'Truong Quoc Te BIS - Lab 1',false,'2026-05-06 09:00:00','2026-05-07 09:00:00'),
  (7,7,'2026-05-15 08:00:00','2026-05-15 10:00:00','FPTU AI For Highschool L3 - Buoi 1',1,27,NULL,1,3,'Truong Quoc Te BIS - Lab 2',false,'2026-05-06 09:00:00','2026-05-07 09:00:00'),
  (7,8,'2026-05-15 08:00:00','2026-05-15 10:00:00','FPTU AI For Highschool L3 - Buoi 2',1,28,NULL,1,3,'Truong Quoc Te BIS - Lab 2',false,'2026-05-06 09:00:00','2026-05-07 09:00:00'),
  (7,9,'2026-05-15 08:00:00','2026-05-15 10:00:00','FPTU AI For Highschool L3 - Buoi 3',1,29,NULL,1,3,'Truong Quoc Te BIS - Lab 2',false,'2026-05-06 09:00:00','2026-05-07 09:00:00'),
  (7,10,'2026-05-15 08:00:00','2026-05-15 10:00:00','FPTU AI For Highschool L4 - Buoi 1',1,30,NULL,1,3,'Truong Quoc Te BIS - Lab 3',false,'2026-05-06 09:00:00','2026-05-07 09:00:00'),
  (7,11,'2026-05-15 08:00:00','2026-05-15 10:00:00','FPTU AI For Highschool L4 - Buoi 2',1,31,NULL,1,3,'Truong Quoc Te BIS - Lab 3',false,'2026-05-06 09:00:00','2026-05-07 09:00:00'),
  (7,12,'2026-05-15 08:00:00','2026-05-15 10:00:00','FPTU AI For Highschool L4 - Buoi 3',1,32,NULL,1,3,'Truong Quoc Te BIS - Lab 3',false,'2026-05-06 09:00:00','2026-05-07 09:00:00'),
  (7,13,'2026-05-15 08:00:00','2026-05-15 10:00:00','FPTU AI For Highschool L5 - Buoi 1',1,33,NULL,1,3,'Truong Quoc Te BIS - Lab 4',false,'2026-05-06 09:00:00','2026-05-07 09:00:00'),
  (7,14,'2026-05-15 08:00:00','2026-05-15 10:00:00','FPTU AI For Highschool L5 - Buoi 2',1,34,NULL,1,3,'Truong Quoc Te BIS - Lab 4',false,'2026-05-06 09:00:00','2026-05-07 09:00:00'),
  (7,15,'2026-05-15 13:30:00','2026-05-15 15:30:00','FPTU AI For Highschool L5 - Buoi 3',1,35,NULL,1,3,'Truong Quoc Te BIS - Lab 4',false,'2026-05-06 09:00:00','2026-05-07 09:00:00'),
  (7,16,'2026-05-15 15:45:00','2026-05-15 17:45:00','FPTU AI For Highschool L6 - Buoi 1',1,36,NULL,1,3,'Truong Quoc Te BIS - Hall A',false,'2026-05-06 09:00:00','2026-05-07 09:00:00'),
  (7,17,'2026-05-15 18:00:00','2026-05-15 20:00:00','FPTU AI For Highschool L6 - Buoi 2',1,37,NULL,1,3,'Truong Quoc Te BIS - Hall A',false,'2026-05-06 09:00:00','2026-05-07 09:00:00'),

  -- REQ-008: bổ sung đủ Event 1 - Tech Day/AI Education Day 2026 buổi 2-3
  (8,2,'2026-05-10 10:00:00','2026-05-10 12:00:00','Tech Day - trai nghiem drone va VR',1,NULL,2,2,2,'FSTEM HQ - Khu trai nghiem VR/Drone',false,'2026-05-07 08:30:00','2026-05-07 08:30:00'),
  (8,3,'2026-05-10 13:30:00','2026-05-10 15:30:00','Tech Day - lop hoc thu AI va Microbit',1,NULL,3,2,2,'FSTEM HQ - Lab STEM',false,'2026-05-07 08:30:00','2026-05-07 08:30:00'),

  -- REQ-009: bổ sung đủ Subject 2 - Teachable Machine buổi 1 còn thiếu
  (9,4,'2026-05-07 13:30:00','2026-05-07 15:30:00','Teachable Machine buoi 1 - gioi thieu va du lieu dau vao bo sung',7,4,NULL,1,1,'THPT Phan Dang Luu - Lab STEM',false,'2026-05-02 14:00:00','2026-05-07 10:00:00');

-- =========================================================
-- S) TEAM_SESSIONS
-- =========================================================
INSERT INTO team_sessions (team_id, session_id, teachers_required, tas_required) VALUES
  -- REQ-001: Team AI Education
  (1,1,1,1),(1,2,1,1),(1,3,1,1),
  -- REQ-002: Team Data & IoT
  (2,4,1,1),(2,5,1,1),
  -- REQ-003 s6,s7: Team AI Education only; s8: BOTH teams
  (1,6,1,1),(1,7,1,1),
  (1,8,1,1),(2,8,1,1),
  -- REQ-004: Team Data & IoT
  (2,9,1,1),(2,10,1,1),
  -- REQ-005: Team Data & IoT
  (2,11,1,1),(2,12,1,1),
  -- REQ-006: Team AI Education
  (1,13,1,1),(1,14,1,1),
  -- REQ-009: Team AI Education
  (1,19,1,1),(1,20,1,1),(1,21,1,1);

-- =========================================================
-- T) RESERVATIONS & EQUIPMENT_RESERVATIONS
-- =========================================================
-- reservation_id:
--  1=REQ001-S1, 2=REQ001-S2, 3=REQ001-S3
--  4=REQ003-S6, 5=REQ003-S7, 6=REQ003-S8
--  7=REQ006-S13 (ONGOING), 8=REQ006-S14
--  9=REQ009-S19, 10=REQ009-S20
INSERT INTO reservations (created_by_member_id, start_at, end_at, created_at) VALUES
  (1,'2026-05-04 07:30:00','2026-05-04 10:30:00','2026-05-03 09:30:00'),
  (1,'2026-05-05 07:30:00','2026-05-05 10:30:00','2026-05-04 09:35:00'),
  (1,'2026-05-06 07:30:00','2026-05-06 10:30:00','2026-05-05 09:40:00'),
  (1,'2026-05-08 13:00:00','2026-05-08 16:00:00','2026-05-07 09:30:00'),
  (1,'2026-05-09 13:00:00','2026-05-09 16:00:00','2026-05-07 09:35:00'),
  (1,'2026-05-11 13:00:00','2026-05-11 16:00:00','2026-05-07 09:40:00'),
  (1,'2026-05-08 07:30:00','2026-05-08 10:30:00','2026-05-07 09:45:00'),
  (1,'2026-05-09 07:30:00','2026-05-09 10:30:00','2026-05-07 09:50:00'),
  (1,'2026-05-04 13:00:00','2026-05-04 16:00:00','2026-05-04 14:30:00'),
  (1,'2026-05-05 13:00:00','2026-05-05 16:00:00','2026-05-05 14:35:00');

INSERT INTO equipment_reservations (reservation_id, equipment_id, is_temporarily_cancelled) VALUES
  (1, 2, false),(1, 8, false),
  (2, 2, false),(2, 8, false),
  (3, 2, false),(3, 8, false),
  (4, 9, false),(4, 14, false),
  (5, 9, false),(5, 14, false),
  (6, 9, false),(6, 14, false),
  (7, 2, false),(7, 8, false),
  (8, 2, false),(8, 8, false),
  (9, 9, false),(9, 14, false),
  (10,9, false),(10,14, false);

-- Gắn reservation_id vào sessions
UPDATE sessions SET reservation_id = 1  WHERE session_id = 1;
UPDATE sessions SET reservation_id = 2  WHERE session_id = 2;
UPDATE sessions SET reservation_id = 3  WHERE session_id = 3;
UPDATE sessions SET reservation_id = 4  WHERE session_id = 6;
UPDATE sessions SET reservation_id = 5  WHERE session_id = 7;
UPDATE sessions SET reservation_id = 6  WHERE session_id = 8;
UPDATE sessions SET reservation_id = 7  WHERE session_id = 13;
UPDATE sessions SET reservation_id = 8  WHERE session_id = 14;
UPDATE sessions SET reservation_id = 9  WHERE session_id = 19;
UPDATE sessions SET reservation_id = 10 WHERE session_id = 20;

-- =========================================================
-- U) ASSIGNMENTS
-- Quy ước sửa theo yêu cầu:
-- - Member co user role = manager => members.role_id = 4
-- - Moi assignment staff_role='teacher' se do manager (member_id=1) phan cong
-- - Teacher assignment mac dinh APPROVED, co approved_at va approved_by_member_id
-- - TA assignment van theo team leader phan cong/duyet tuy tung tinh huong
-- =========================================================
INSERT INTO assignments (
  session_id, staff_member_id, staff_role, status,
  assigned_by_member_id, assigned_at,
  approved_by_member_id, approved_at, reason
) VALUES
  -- REQ-001 S1
  (1, 8,  'teacher', 2, 1, '2026-05-02 10:00:00', 1, '2026-05-02 11:00:00', NULL),
  (1, 16, 'ta',      2, 6, '2026-05-02 10:05:00', 1, '2026-05-02 11:05:00', NULL),

  -- REQ-001 S2
  (2, 8,  'teacher', 2, 1, '2026-05-03 10:00:00', 1, '2026-05-03 11:00:00', NULL),
  (2, 16, 'ta',      2, 6, '2026-05-03 10:05:00', 1, '2026-05-03 11:05:00', NULL),

  -- REQ-001 S3
  (3, 8,  'teacher', 2, 1, '2026-05-04 10:00:00', 1, '2026-05-04 11:00:00', NULL),
  (3, 16, 'ta',      2, 6, '2026-05-04 10:05:00', 1, '2026-05-04 11:05:00', NULL),

  -- REQ-002 S1/S2 - da approve truoc khi cancel
  (4, 12, 'teacher', 2, 1, '2026-05-03 09:00:00', 1, '2026-05-03 10:00:00', NULL),
  (4, 21, 'ta',      2, 7, '2026-05-03 09:05:00', 1, '2026-05-03 10:05:00', NULL),
  (5, 12, 'teacher', 2, 1, '2026-05-03 09:00:00', 1, '2026-05-03 10:00:00', NULL),
  (5, 21, 'ta',      2, 7, '2026-05-03 09:05:00', 1, '2026-05-03 10:05:00', NULL),

  -- REQ-003
  (6, 8,  'teacher', 2, 1, '2026-05-07 10:00:00', 1, '2026-05-07 11:00:00', NULL),
  (6, 16, 'ta',      2, 6, '2026-05-07 10:05:00', 1, '2026-05-07 11:05:00', NULL),

  (7, 9,  'teacher', 2, 1, '2026-05-07 10:10:00', 1, '2026-05-07 11:10:00', NULL),
  (7, 17, 'ta',      2, 6, '2026-05-07 10:15:00', 1, '2026-05-07 11:15:00', NULL),

  (8, 10, 'teacher', 2, 1, '2026-05-07 10:20:00', 1, '2026-05-07 11:20:00', NULL),
  (8, 18, 'ta',      2, 6, '2026-05-07 10:25:00', 1, '2026-05-07 11:25:00', NULL),
  (8, 13, 'teacher', 2, 1, '2026-05-07 10:30:00', 1, '2026-05-07 11:30:00', NULL),
  (8, 22, 'ta',      2, 7, '2026-05-07 10:35:00', 1, '2026-05-07 11:35:00', NULL),

  -- REQ-004
  (9, 14, 'teacher', 2, 1, '2026-05-07 10:00:00', 1, '2026-05-07 11:00:00', NULL),
  (9, 23, 'ta',      1, 7, '2026-05-07 10:05:00', NULL, NULL, NULL),

  (10, 24, 'ta',     3, 7, '2026-05-07 10:05:00', 1, '2026-05-07 15:00:00',
   'TA Tran Van Son lich bi xung dot voi buoi khac, vui long chon TA khac.'),
  (10, 15, 'teacher', 2, 1, '2026-05-07 10:10:00', 1, '2026-05-07 11:10:00', NULL),
  (10, 25, 'ta',      1, 7, '2026-05-07 16:00:00', NULL, NULL,
   'Sau khi TA cu bi reject, TL da de xuat TA moi cho session nay.'),

  -- REQ-005
  (11, NULL, 'teacher', 1, NULL, NULL, NULL, NULL, NULL),
  (11, NULL, 'ta',      1, NULL, NULL, NULL, NULL, NULL),
  (12, NULL, 'teacher', 1, NULL, NULL, NULL, NULL, NULL),
  (12, NULL, 'ta',      1, NULL, NULL, NULL, NULL, NULL),

  -- REQ-006
  (13, 8,  'teacher', 2, 1, '2026-05-07 10:20:00', 1, '2026-05-07 11:20:00', NULL),
  (13, 16, 'ta',      2, 6, '2026-05-07 10:25:00', 1, '2026-05-07 11:25:00', NULL),
  (14, 9,  'teacher', 2, 1, '2026-05-07 10:30:00', 1, '2026-05-07 11:30:00', NULL),
  (14, 19, 'ta',      2, 6, '2026-05-07 10:35:00', 1, '2026-05-07 11:35:00', NULL),

  -- REQ-009
  (19, 10, 'teacher', 2, 1, '2026-05-03 15:00:00', 1, '2026-05-03 16:00:00', NULL),
  (19, 18, 'ta',      2, 6, '2026-05-03 15:05:00', 1, '2026-05-03 16:05:00', NULL),
  (20, 10, 'teacher', 2, 1, '2026-05-03 15:10:00', 1, '2026-05-03 16:10:00', NULL),
  (20, 18, 'ta',      2, 6, '2026-05-03 15:15:00', 1, '2026-05-03 16:15:00', NULL),
  (21, 10, 'teacher', 4, 1, '2026-05-03 15:20:00', NULL, NULL,
   'Huy: Session bi huy do truong to chuc su kien noi bo ngay 06/05/2026.'),
  (21, 18, 'ta',      4, 6, '2026-05-03 15:25:00', NULL, NULL,
   'Huy: Session bi huy do truong to chuc su kien noi bo ngay 06/05/2026.');

-- =========================================================
-- V) ATTENDANCE
-- - Tao san cho cac assignment da APPROVED
-- - Session COMPLETED: bat buoc day du checkin/checkout + img
-- - Teacher attendance_by_member_id:
--     + Neu session co team/TA tham gia: do team leader diem danh
--     + Neu chi co teacher: teacher tu diem danh neu co user, nguoc lai manager diem danh
-- =========================================================
INSERT INTO attendance (
  member_id, session_id, checkin_at, checkout_at, imgcheckin, imgcheckout,
  attendance_by_member_id, note
) VALUES
  -- REQ-001 S1 COMPLETED
  (8,  1, '2026-05-04 07:55:00','2026-05-04 10:05:00',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   6, 'Dung gio'),
  (16, 1, '2026-05-04 07:58:00','2026-05-04 10:02:00',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   6, 'Dung gio'),

  -- REQ-001 S2 COMPLETED
  (8,  2, '2026-05-05 08:00:00','2026-05-05 10:00:00',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   6, NULL),
  (16, 2, '2026-05-05 08:06:00','2026-05-05 10:00:00',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   6, 'Tre 6 phut'),

  -- REQ-001 S3 COMPLETED
  (8,  3, '2026-05-06 07:57:00','2026-05-06 10:03:00',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   6, NULL),
  (16, 3, '2026-05-06 08:00:00','2026-05-06 10:00:00',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   6, NULL),

  -- REQ-002 CANCELLED: da tao attendance truoc khi huy, chua checkin
  (12, 4, NULL, NULL, NULL, NULL, 7, 'Session bi huy truoc khi dien ra'),
  (21, 4, NULL, NULL, NULL, NULL, 7, 'Session bi huy truoc khi dien ra'),
  (12, 5, NULL, NULL, NULL, NULL, 7, 'Session bi huy truoc khi dien ra'),
  (21, 5, NULL, NULL, NULL, NULL, 7, 'Session bi huy truoc khi dien ra'),

  -- REQ-003 / REQ-004 / REQ-006 future-ongoing
  (8,  6, NULL, NULL, NULL, NULL, 6, NULL),
  (16, 6, NULL, NULL, NULL, NULL, 6, NULL),
  (9,  7, NULL, NULL, NULL, NULL, 6, NULL),
  (17, 7, NULL, NULL, NULL, NULL, 6, NULL),
  (10, 8, NULL, NULL, NULL, NULL, 6, NULL),
  (18, 8, NULL, NULL, NULL, NULL, 6, NULL),
  (13, 8, NULL, NULL, NULL, NULL, 6, NULL),
  (22, 8, NULL, NULL, NULL, NULL, 7, NULL),
  (14, 9, NULL, NULL, NULL, NULL, 7, NULL),

  -- REQ-006 S13 ONGOING
  (8,  13, '2026-05-08 07:58:00', NULL,
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   NULL,
   6, 'Dung gio'),
  (16, 13, '2026-05-08 08:00:00', NULL,
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   NULL,
   6, NULL),

  -- REQ-006 S14 ASSIGNED
  (9,  14, NULL, NULL, NULL, NULL, 6, NULL),
  (19, 14, NULL, NULL, NULL, NULL, 6, NULL),

  -- REQ-009 S19 COMPLETED
  (10, 19, '2026-05-04 13:28:00','2026-05-04 15:33:00',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   6, NULL),
  (18, 19, '2026-05-04 13:30:00','2026-05-04 15:30:00',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   6, NULL),

  -- REQ-009 S20 COMPLETED
  (10, 20, '2026-05-05 13:29:00','2026-05-05 15:32:00',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   6, NULL),
  (18, 20, '2026-05-05 13:30:00','2026-05-05 15:30:00',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   'https://cdn.24h.com.vn/upload/3-2020/images/2020-09-09/Xu-huong-diem-danh-hoc-duong-voi-tri-tue-nhan-tao-diem-danh-hoc-duong-3-1599622837-809-width660height443.jpg',
   6, NULL);

-- =========================================================
-- W) BORROWINGS & EQUIPMENT_BORROWINGS
-- Luong nghiep vu:
-- - Manager tao reservation truoc cho session
-- - Equipment supervisor xac nhan tung thiet bi trong equipment_reservations
--   + false = da xac nhan
--   + true  = tu choi / tam huy
--   + null  = chua xac nhan
-- - Khi session da/ dang dien ra, 1 member tham gia session se dai dien di muon
--   cac thiet bi da duoc xac nhan, tao thanh 1 borrowing gan voi session do
--
-- Trong data mau nay:
-- - Session 1,2,3,19,20 da COMPLETED va co reservation da xac nhan
--   => deu co borrowing tuong ung
-- - Session 13 dang ONGOING va co reservation da xac nhan
--   => da co borrowing dang muon
-- - Session 6,7,8,14 moi ASSIGNED / chua dien ra
--   => da co reservation nhung chua tao borrowing
-- =========================================================
INSERT INTO borrowings (
  status, description, note,
  borrowed_by_member_id, lent_by_member_id,
  returned_due_date, created_at
) VALUES
  (3,'Muon thiet bi cho REQ-001 / Session 1 tu reservation #1',
   'TA Phan Van An dai dien nhan 2 thiet bi da duoc equipment supervisor xac nhan truoc buoi hoc. Da tra day du sau session.',
   16, 2, '2026-05-04 12:00:00','2026-05-04 07:15:00'),

  (3,'Muon thiet bi cho REQ-001 / Session 2 tu reservation #2',
   'TA Phan Van An tiep tuc dai dien nhan 2 thiet bi da xac nhan. Da tra day du sau session.',
   16, 2, '2026-05-05 12:00:00','2026-05-05 07:15:00'),

  (3,'Muon thiet bi cho REQ-001 / Session 3 tu reservation #3',
   'GV Vu Hoang Long dai dien nhan 2 thiet bi da xac nhan. Da tra day du sau session tong ket.',
   8, 2, '2026-05-06 12:00:00','2026-05-06 07:10:00'),

  (1,'Muon thiet bi cho REQ-006 / Session 1 tu reservation #7',
   'TA Phan Van An dang dai dien nhan 2 thiet bi da duoc xac nhan cho buoi hoc dang dien ra ngay 08/05/2026.',
   16, 2, '2026-05-08 17:00:00','2026-05-08 07:20:00'),

  (3,'Muon thiet bi cho REQ-009 / Session 1 tu reservation #9',
   'TA To Minh Cuong dai dien nhan 2 thiet bi da duoc xac nhan. Da tra day du sau session.',
   18, 3, '2026-05-04 18:00:00','2026-05-04 12:45:00'),

  (3,'Muon thiet bi cho REQ-009 / Session 2 tu reservation #10',
   'TA To Minh Cuong dai dien nhan 2 thiet bi da duoc xac nhan. Da tra day du sau session.',
   18, 3, '2026-05-05 18:00:00','2026-05-05 12:45:00');

INSERT INTO equipment_borrowings (
  borrowing_id, equipment_id, status,
  checkout_at, checkin_at, received_by_member_id
) VALUES
  -- Session 1 / reservation 1: eq 2,8 da duoc xac nhan => da muon va da tra
  (1, 2, 2, '2026-05-04 07:15:00','2026-05-04 10:40:00', 2),
  (1, 8, 2, '2026-05-04 07:15:00','2026-05-04 10:40:00', 2),

  -- Session 2 / reservation 2
  (2, 2, 2, '2026-05-05 07:15:00','2026-05-05 10:35:00', 2),
  (2, 8, 2, '2026-05-05 07:15:00','2026-05-05 10:35:00', 2),

  -- Session 3 / reservation 3
  (3, 2, 2, '2026-05-06 07:10:00','2026-05-06 10:45:00', 2),
  (3, 8, 2, '2026-05-06 07:10:00','2026-05-06 10:45:00', 2),

  -- Session 13 / reservation 7 dang ONGOING
  (4, 2, 1, '2026-05-08 07:20:00', NULL, NULL),
  (4, 8, 1, '2026-05-08 07:20:00', NULL, NULL),

  -- Session 19 / reservation 9
  (5, 9, 2, '2026-05-04 12:45:00','2026-05-04 15:50:00', 3),
  (5,14, 2, '2026-05-04 12:45:00','2026-05-04 15:50:00', 3),

  -- Session 20 / reservation 10
  (6, 9, 2, '2026-05-05 12:45:00','2026-05-05 15:45:00', 3),
  (6,14, 2, '2026-05-05 12:45:00','2026-05-05 15:45:00', 3);

-- Gan borrowing_id vao cac session da/ dang co borrowing thuc te
UPDATE sessions SET borrowing_id = 1 WHERE session_id = 1;
UPDATE sessions SET borrowing_id = 2 WHERE session_id = 2;
UPDATE sessions SET borrowing_id = 3 WHERE session_id = 3;
UPDATE sessions SET borrowing_id = 4 WHERE session_id = 13;
UPDATE sessions SET borrowing_id = 5 WHERE session_id = 19;
UPDATE sessions SET borrowing_id = 6 WHERE session_id = 20;

-- Dong bo trang thai equipment theo equipment_borrowings
-- equipment_borrowings.status: 1=BORROWED, 2=RETURNED, 3=DAMAGED, 4=LOST
-- equipment.status:            1=AVAILABLE, 2=BORROWED, 3=DAMAGED, 4=LOST, 5=UNAVAILABLE
-- Uu tien mapping: LOST > DAMAGED > BORROWED > AVAILABLE
UPDATE equipment SET status = 1;

UPDATE equipment e
SET status = 4
WHERE EXISTS (
  SELECT 1
  FROM equipment_borrowings eb
  WHERE eb.equipment_id = e.equipment_id
    AND eb.status = 4
);

UPDATE equipment e
SET status = 3
WHERE e.status <> 4
  AND EXISTS (
    SELECT 1
    FROM equipment_borrowings eb
    WHERE eb.equipment_id = e.equipment_id
      AND eb.status = 3
  );

UPDATE equipment e
SET status = 2
WHERE e.status NOT IN (3, 4)
  AND EXISTS (
    SELECT 1
    FROM equipment_borrowings eb
    WHERE eb.equipment_id = e.equipment_id
      AND eb.status = 1
  );

-- =========================================================
-- X) WALLETS
-- =========================================================
INSERT INTO wallets (member_id, wallet_name, balance, description, created_at) VALUES
  (1,'Quy Chung He Thong',   0,'Quy chinh cua to chuc, ghi nhan toan bo thu chi',  '2026-05-01 08:00:00'),
  (1,'Quy Dong Gop Member',  0,'Nhan cac khoan dong gop tu thanh vien',             '2026-05-01 08:00:00'),
  (6,'Quy Team AI Education',0,'Quan ly chi phi hoat dong Team AI Education',       '2026-05-01 09:00:00'),
  (7,'Quy Team Data & IoT',  0,'Quan ly chi phi hoat dong Team Data & IoT',         '2026-05-01 09:00:00');

-- =========================================================
-- Y) TASK_REPORTS
-- Moi member tham gia session COMPLETED deu co task report cho session do
-- =========================================================
INSERT INTO task_reports (member_id, request_id, session_id, title, description, start_at, end_at, created_at) VALUES
  (8,  1, 1, 'Bao cao GV - AI First S1', 'Tong quan tot, hoc vien tuong tac tich cuc.',
   '2026-05-04 08:00:00','2026-05-04 10:00:00','2026-05-04 11:00:00'),
  (16, 1, 1, 'Bao cao TA - AI First S1', 'Ho tro setup lop hoc va giai dap cho hoc vien.',
   '2026-05-04 08:00:00','2026-05-04 10:00:00','2026-05-04 11:10:00'),

  (8,  1, 2, 'Bao cao GV - AI First S2', 'Hoc vien da viet prompt va thiet ke bai hoc co ban.',
   '2026-05-05 08:00:00','2026-05-05 10:00:00','2026-05-05 11:00:00'),
  (16, 1, 2, 'Bao cao TA - AI First S2', 'Ho tro tai lieu in va huong dan chia nhom.',
   '2026-05-05 08:00:00','2026-05-05 10:00:00','2026-05-05 11:10:00'),

  (8,  1, 3, 'Bao cao GV - AI First S3', 'Hoan tat mini lesson plan va trinh bay nhom.',
   '2026-05-06 08:00:00','2026-05-06 10:00:00','2026-05-06 11:00:00'),
  (16, 1, 3, 'Bao cao TA - AI First S3', 'Thu hoi tai lieu va ho tro tong ket cuoi buoi.',
   '2026-05-06 08:00:00','2026-05-06 10:00:00','2026-05-06 11:10:00'),

  (10, 9, 19,'Bao cao GV - Teachable Machine S1', 'Hoc sinh huan luyen mo hinh hinh anh thanh cong.',
   '2026-05-04 13:30:00','2026-05-04 15:30:00','2026-05-04 16:00:00'),
  (18, 9, 19,'Bao cao TA - Teachable Machine S1', 'Ho tro thu thap du lieu mau va chia nhom.',
   '2026-05-04 13:30:00','2026-05-04 15:30:00','2026-05-04 16:10:00'),

  (10, 9, 20,'Bao cao GV - Teachable Machine S2', 'Hoc sinh toi uu bo du lieu va danh gia ket qua tot.',
   '2026-05-05 13:30:00','2026-05-05 15:30:00','2026-05-05 16:00:00'),
  (18, 9, 20,'Bao cao TA - Teachable Machine S2', 'Ho tro setup may, cap nguon va tong ket du lieu.',
   '2026-05-05 13:30:00','2026-05-05 15:30:00','2026-05-05 16:10:00');

-- =========================================================
-- Z) TRANSACTIONS & EXPENSES & CONTRIBUTIONS
-- Các expense APPROVED deu co payment_img, approved_at, approved_by_member_id
-- va transaction tương ứng
-- =========================================================
INSERT INTO transactions (wallet_id, amount, transactiontype, description, transaction_date, created_by) VALUES
  -- EXPENSE (type=1)
  (3, 150000, 1,'Van chuyen thiet bi den THPT Le Quy Don - S1', '2026-05-04 11:30:00', 8),
  (3,  80000, 1,'Mua nuoc uong cho team AI First S1',            '2026-05-04 11:35:00', 16),
  (3, 120000, 1,'In tai lieu handout cho AI First S2',           '2026-05-05 11:30:00', 16),
  (3, 100000, 1,'Mua vat tu phu tro cho AI First S3',            '2026-05-06 11:30:00', 8),
  (3, 200000, 1,'Van chuyen thiet bi den Phan Dang Luu S1',      '2026-05-04 16:20:00', 10),
  (3, 100000, 1,'Mua nuoc uong cho team Teachable Machine S2',   '2026-05-05 16:20:00', 18),
  -- CONTRIBUTION (type=2)
  (2, 200000, 2,'Dong gop quy thang 5/2026 - Vu Hoang Long',     '2026-05-02 08:00:00', 8),
  (2, 200000, 2,'Dong gop quy thang 5/2026 - Dang Thi Mai',      '2026-05-02 09:00:00', 9),
  (2, 200000, 2,'Dong gop quy thang 5/2026 - Trinh Van Nam',     '2026-05-02 09:30:00', 12),
  (2, 200000, 2,'Dong gop quy thang 5/2026 - Hoang Thi Yen',     '2026-05-02 10:00:00', 13);

INSERT INTO expenses (
  task_report_id, transaction_id, amount, description, payment_img,
  approved_by_member_id, approved_at, reject_reason, status, created_at
) VALUES
  (1, 1, 150000,'Van chuyen thiet bi den THPT Le Quy Don - S1',
   'https://inkythuatso.com/uploads/thumbnails/800/2023/03/hinh-anh-chuyen-tien-thanh-cong-vi-momo-2-07-12-32-54.jpg',
   1,'2026-05-04 11:40:00',NULL, 2,'2026-05-04 11:20:00'),

  (2, 2,  80000,'Mua nuoc uong cho team AI First S1',
   'https://inkythuatso.com/uploads/thumbnails/800/2023/03/hinh-anh-chuyen-tien-thanh-cong-vi-momo-2-07-12-32-54.jpg',
   1,'2026-05-04 11:45:00',NULL, 2,'2026-05-04 11:25:00'),

  (4, 3, 120000,'In tai lieu handout cho AI First S2',
   'https://inkythuatso.com/uploads/thumbnails/800/2023/03/hinh-anh-chuyen-tien-thanh-cong-vi-momo-2-07-12-32-54.jpg',
   1,'2026-05-05 11:40:00',NULL, 2,'2026-05-05 11:20:00'),

  (5, NULL, 90000,'Mua bang dinh de dan poster demo cho AI First S3',
   NULL,
   NULL,NULL,
   'Khoan chi nay can bo sung hinh anh thanh toan hop le.',
   3,'2026-05-06 11:20:00'),

  (6, 4, 100000,'Mua vat tu phu tro cho AI First S3',
   'https://inkythuatso.com/uploads/thumbnails/800/2023/03/hinh-anh-chuyen-tien-thanh-cong-vi-momo-2-07-12-32-54.jpg',
   1,'2026-05-06 11:50:00',NULL, 2,'2026-05-06 11:30:00'),

  (7, 5, 200000,'Van chuyen thiet bi den Phan Dang Luu S1',
   'https://inkythuatso.com/uploads/thumbnails/800/2023/03/hinh-anh-chuyen-tien-thanh-cong-vi-momo-2-07-12-32-54.jpg',
   1,'2026-05-04 16:30:00',NULL, 2,'2026-05-04 16:10:00'),

  (10, 6, 100000,'Mua nuoc uong cho team Teachable Machine S2',
   'https://inkythuatso.com/uploads/thumbnails/800/2023/03/hinh-anh-chuyen-tien-thanh-cong-vi-momo-2-07-12-32-54.jpg',
   1,'2026-05-05 16:30:00',NULL, 2,'2026-05-05 16:10:00'),

  (8, NULL, 150000,'Mua bo mau in them cho hoc sinh Teachable Machine S1',
   NULL, NULL, NULL, NULL, 1,'2026-05-04 16:15:00');

INSERT INTO contributions (member_id, transaction_id, amount, description, payment_img, created_at) VALUES
  (8,  7,  200000,'Dong gop quy thang 5/2026', NULL,'2026-05-02 08:00:00'),
  (9,  8,  200000,'Dong gop quy thang 5/2026', NULL,'2026-05-02 09:00:00'),
  (12, 9,  200000,'Dong gop quy thang 5/2026', NULL,'2026-05-02 09:30:00'),
  (13, 10, 200000,'Dong gop quy thang 5/2026', NULL,'2026-05-02 10:00:00');

-- Cap nhat so du wallet o muc co y nghia nghiep vu
UPDATE wallets SET balance = -750000 WHERE wallet_id = 3;
UPDATE wallets SET balance = 800000  WHERE wallet_id = 2;

-- =========================================================
-- AA) CONTRACTS
-- Moi session da COMPLETED deu co contract
-- =========================================================
INSERT INTO contracts (created_by_member_id, session_id, amount, contract_code, is_paid, created_at, updated_at) VALUES
  (1, 1, 3000000,'CTR-2026-001-S1', true, '2026-05-02 10:00:00','2026-05-04 11:00:00'),
  (1, 2, 3000000,'CTR-2026-001-S2', true, '2026-05-02 10:00:00','2026-05-05 11:00:00'),
  (1, 3, 3000000,'CTR-2026-001-S3', true, '2026-05-02 10:00:00','2026-05-06 11:00:00'),
  (1, 6, 3500000,'CTR-2026-003-S1', false,'2026-05-07 10:00:00','2026-05-07 10:00:00'),
  (1, 7, 3500000,'CTR-2026-003-S2', false,'2026-05-07 10:00:00','2026-05-07 10:00:00'),
  (1, 8, 3500000,'CTR-2026-003-S3', false,'2026-05-07 10:00:00','2026-05-07 10:00:00'),
  (1,19, 3000000,'CTR-2026-009-S1', true, '2026-05-03 15:00:00','2026-05-04 16:00:00'),
  (1,20, 3000000,'CTR-2026-009-S2', true, '2026-05-03 15:00:00','2026-05-05 16:00:00');

-- Yeu cau bo sung: member co user role manager => members.role_id = 4
UPDATE members
SET role_id = 4
WHERE user_id IN (SELECT user_id FROM users WHERE role_id = 1);


-- =========================================================
-- AB) NOTIFICATIONS
-- =========================================================
INSERT INTO notifications (member_id, type, title, message, created_at, read_at) VALUES
  -- REQ-001
  (4,'REQUEST','Yeu cau REQ-001 da duoc tao',
   'REQ-2026-001 Drone Co Ban - THPT Le Quy Don da gui, dang cho phe duyet.',
   '2026-05-01 10:05:00','2026-05-01 10:10:00'),
  (6,'REQUEST','REQ-001 duoc phe duyet - can phan cong',
   'REQ-2026-001 Drone CB da duoc phe duyet. Vui long phan cong GV va TA cho 3 buoi.',
   '2026-05-01 09:05:00','2026-05-01 09:30:00'),
  (8,'ASSIGNMENT','Ban duoc phan cong day buoi hoc',
   'TL Le Anh Khoa phan cong ban day 3 buoi Drone CB tai THPT Le Quy Don (10-24/03/2026).',
   '2026-05-01 10:05:00','2026-05-01 10:30:00'),
  (8,'ASSIGNMENT','Phan cong duoc Manager phe duyet',
   'Manager da phe duyet phan cong day 3 buoi Drone CB - THPT Le Quy Don.',
   '2026-05-01 09:05:00','2026-05-01 09:30:00'),

  -- REQ-002 CANCELLED
  (5,'REQUEST','REQ-002 bi Manager huy',
   'Manager da huy REQ-2026-002 ArmBot CB - THPT Tran Dai Nghia. Ly do: truong doi lich sang thang 5.',
   '2026-05-01 15:05:00','2026-05-01 15:30:00'),
  (12,'SESSION','Cac session bi huy - REQ-002',
   'Cac buoi hoc ArmBot CB tai THPT Tran Dai Nghia (17 & 25/03) bi huy do Request bi Manager huy.',
   '2026-05-01 15:05:00','2026-05-01 16:00:00'),

  -- REQ-003 PUBLISHED
  (4,'REQUEST','REQ-003 da duoc phe duyet',
   'REQ-2026-003 Drone Lap Trinh - THPT NTMK da duoc phe duyet. Dang trong qua trinh phan cong.',
   '2026-05-01 09:05:00','2026-05-01 09:30:00'),
  (6,'REQUEST','REQ-003 - tat ca assignment da duoc duyet, chuyen sang Published',
   'REQ-2026-003 tat ca session da co trang thai Assigned. Request da chuyen sang Published.',
   '2026-05-01 10:05:00','2026-05-01 10:30:00'),

  -- REQ-004 ASSIGNING - assignment rejected
  (7,'ASSIGNMENT','Assignment REQ-004 S10 bi Manager tu choi',
   'Manager tu choi assignment TA Tran Van Son buoi 2 REQ-004. Ly do: lich xung dot. Vui long phan cong lai.',
   '2026-05-01 09:05:00','2026-05-01 09:30:00'),

  -- REQ-005 APPROVED
  (5,'REQUEST','REQ-005 da duoc phe duyet, cho phan cong',
   'REQ-2026-005 ArmBot CB - THCS Nguyen Du da duoc Manager phe duyet. Can phan cong GV va TA.',
   '2026-05-01 09:05:00','2026-05-01 09:30:00'),
  (7,'REQUEST','REQ-005 can phan cong GV va TA',
   'REQ-2026-005 co 2 session can duoc phan cong. Vui long phan cong thanh vien team.',
   '2026-05-01 09:10:00',NULL),

  -- REQ-006 ONGOING
  (8,'SESSION','Buoi hoc dang dien ra - REQ-006 S1',
   'Buoi 1 Drone CB tai THPT Binh Thanh dang dien ra (08/05/2026 08:00-10:00). Nho diem danh dung gio.',
   '2026-05-01 07:55:00','2026-05-01 07:58:00'),

  -- REQ-007 PENDING (rejected 2 lần)
  (4,'REQUEST','REQ-007 bi Manager tu choi lan 1',
   'Manager tu choi REQ-2026-007 STEM Summer Camp lan 1. Ly do: trung lich noi bo ngay 05/04.',
   '2026-05-01 10:00:00','2026-05-01 10:30:00'),
  (4,'REQUEST','REQ-007 bi Manager tu choi lan 2',
   'Manager tu choi REQ-2026-007 lan 2. Ly do: so luong TA (5) vuot kha nang cung ung, giam con 3.',
   '2026-05-01 14:00:00','2026-05-01 14:30:00'),
  (1,'REQUEST','REQ-007 da duoc chinh sua, cho duyet lai',
   'PC Nguyen Thi Hoa da chinh sua REQ-2026-007 STEM Summer Camp va nop lai. Vui long xem xet.',
   '2026-05-01 09:05:00',NULL),

  -- REQ-009 COMPLETED (session 3 cancelled)
  (10,'SESSION','Session 3 REQ-009 bi huy',
   'Session 3 Drone SDK tai THPT Phan Dang Luu (22/03) bi huy do truong co su kien noi bo.',
   '2026-05-01 10:05:00','2026-05-01 10:30:00'),
  (4,'REQUEST','REQ-009 da hoan thanh',
   'REQ-2026-009 Drone SDK - THPT Phan Dang Luu da hoan thanh (2/3 session completed, 1 cancelled).',
   '2026-05-01 16:00:00','2026-05-01 09:00:00'),

  -- Borrowings
  (8,'BORROWING','Phieu muon thiet bi tao thanh cong',
   'Phieu muon: DJI Tello EDU #3 (EQ-TELLO-003). Nguoi cho muon: Tran Quoc Bao. Han tra: 23/03/2026.',
   '2026-05-01 07:05:00','2026-05-01 07:30:00'),
  (10,'BORROWING','Nhac nho: RPi #2 qua han tra va bi bao mat',
   'Raspberry Pi 4B #2 (EQ-RPI-002) da qua han tra 12 ngay va duoc bao la mat. Vui long lien he ngay.',
   '2026-05-01 08:00:00',NULL),
  (12,'BORROWING','uArm Swift Pro #2 bi bao hong sau khi tra',
   'uArm Swift Pro #2 (EQ-UARM-002) da duoc ghi nhan la bi hu sau khi GV Trinh Van Nam tra lai.',
   '2026-05-01 10:05:00','2026-05-01 11:00:00'),

  -- Expenses
  (8,'TRANSACTION','Cac khoan chi S1 REQ-001 duoc Manager duyet',
   'Manager phe duyet 2 khoan chi Drone CB S1: van chuyen 150k, nuoc 80k.',
   '2026-05-01 09:15:00','2026-05-01 09:45:00'),
  (8,'TRANSACTION','Khoan chi mua bang dinh bi tu choi',
   'Manager tu choi Expense 90k - Mua bang dinh. Ly do: can kem hoa don hop le.',
   '2026-05-01 10:05:00','2026-05-01 10:30:00'),
  (8,'TRANSACTION','Contribution quy thang 3/2026',
   'Ban da dong gop 200.000 VND vao Quy Dong Gop Member thang 3/2026.',
   '2026-05-01 08:05:00','2026-05-01 08:30:00');

-- =========================================================
-- AC) AUDIT LOGS
-- entity_type: 1=ASSIGNMENT, 2=ATTENDANCE, 3=AUTH_SESSION,
--   4=BORROWING, 5=CATEGORY, 6=COURSE, 7=EQUIPMENT,
--   8=RESERVATION, 9=EVENT, 10=USER, 11=MEMBER,
--   12=REQUEST, 13=SESSION, 14=SKILL, 15=SUBJECT_SESSION,
--   16=SUBJECT, 17=TASK_REPORT, 18=TEAM, 19=TOPIC, 20=TRANSACTION
-- =========================================================
INSERT INTO audit_logs (user_id, action, entity_type, entity_id, description, created_at) VALUES

  -- ===== entity_type=1: ASSIGNMENT =====
  (6,'ASSIGN_MEMBER',1,1,
   'Team Leader Le Anh Khoa đã phân công Vu Hoang Long (MemberId: 8) dạy buổi 1 - REQ-2026-001',
   '2026-05-01 10:00:00'),
  (6,'ASSIGN_MEMBER',1,2,
   'Team Leader Le Anh Khoa đã phân công Phan Van An (MemberId: 16) dạy buổi 1 - REQ-2026-001',
   '2026-05-01 10:05:00'),
  (6,'ASSIGN_MEMBER',1,11,
   'Team Leader Le Anh Khoa đã phân công Vu Hoang Long (MemberId: 8) dạy buổi 1 - REQ-2026-003',
   '2026-05-01 10:00:00'),
  (7,'ASSIGN_MEMBER',1,15,
   'Team Leader Pham Thi Ngoc đã phân công Hoang Thi Yen (MemberId: 13) dạy buổi 3 - REQ-2026-003',
   '2026-05-01 11:00:00'),
  (7,'ASSIGN_MEMBER',1,19,
   'Team Leader Pham Thi Ngoc đã phân công Ly Minh Tuan (MemberId: 14) dạy buổi 1 - REQ-2026-004',
   '2026-05-01 10:00:00'),
  (7,'ASSIGN_MEMBER',1,21,
   'Team Leader Pham Thi Ngoc đã phân công Tran Van Son (MemberId: 24) dạy buổi 2 - REQ-2026-004',
   '2026-05-01 10:05:00'),
  (7,'ASSIGN_MEMBER',1,23,
   'Team Leader Pham Thi Ngoc đã phân công Cao Thi Diem (MemberId: 15) dạy buổi 2 - REQ-2026-004 (sau reject)',
   '2026-05-01 09:00:00'),
  (7,'ASSIGN_MEMBER',1,24,
   'Team Leader Pham Thi Ngoc đã phân công Vo Thi Tam (MemberId: 25) dạy buổi 2 - REQ-2026-004 (sau reject)',
   '2026-05-01 09:10:00'),
  (6,'ASSIGN_MEMBER',1,31,
   'Team Leader Le Anh Khoa đã phân công Vu Hoang Long (MemberId: 8) dạy buổi 1 - REQ-2026-006',
   '2026-05-01 10:00:00'),
  (1,'APPROVE_ASSIGNMENT',1,1,
   'Manager Nguyen Van Minh đã phê duyệt phân công Vu Hoang Long (MemberId: 8) dạy buổi 1 - REQ-2026-001',
   '2026-05-01 09:00:00'),
  (1,'APPROVE_ASSIGNMENT',1,11,
   'Manager Nguyen Van Minh đã phê duyệt phân công Vu Hoang Long (MemberId: 8) dạy buổi 1 - REQ-2026-003',
   '2026-05-01 09:00:00'),
  (1,'APPROVE_ASSIGNMENT',1,15,
   'Manager Nguyen Van Minh đã phê duyệt phân công Hoang Thi Yen (MemberId: 13) dạy buổi 3 - REQ-2026-003',
   '2026-05-01 09:10:00'),
  (1,'REJECT_ASSIGNMENT',1,21,
   'Manager Nguyen Van Minh đã từ chối phân công lần 1 cho Tran Van Son (MemberId: 24) dạy buổi 2 - REQ-2026-004. Lý do: Lịch bị xung đột.',
   '2026-05-01 09:00:00'),

  -- ===== entity_type=2: ATTENDANCE =====
  (6,'CHECK_IN',2,1,
   'Le Anh Khoa đã check-in 2 thành viên (MemberId: 8, 16) tại buổi 1 - REQ-2026-001',
   '2026-05-01 07:58:00'),
  (6,'CHECK_OUT',2,1,
   'Le Anh Khoa đã check-out 2 thành viên (MemberId: 8, 16) tại buổi 1 - REQ-2026-001',
   '2026-05-01 10:05:00'),
  (6,'CHECK_IN',2,2,
   'Le Anh Khoa đã check-in 2 thành viên (MemberId: 8, 16) tại buổi 2 - REQ-2026-001',
   '2026-05-01 08:02:00'),
  (6,'CHECK_OUT',2,2,
   'Le Anh Khoa đã check-out 2 thành viên (MemberId: 8, 16) tại buổi 2 - REQ-2026-001',
   '2026-05-01 10:01:00'),
  (6,'CHECK_IN',2,3,
   'Le Anh Khoa đã check-in 2 thành viên (MemberId: 8, 16) tại buổi 3 - REQ-2026-001',
   '2026-05-01 07:59:00'),
  (6,'CHECK_OUT',2,3,
   'Le Anh Khoa đã check-out 2 thành viên (MemberId: 8, 16) tại buổi 3 - REQ-2026-001',
   '2026-05-01 10:03:00'),
  (6,'CHECK_IN',2,13,
   'Le Anh Khoa đã check-in 2 thành viên (MemberId: 8, 16) tại buổi 1 - REQ-2026-006',
   '2026-05-01 07:59:00'),
  (8,'DELEGATE_ATTENDANCE',2,3,
   'Vu Hoang Long đã uỷ quyền điểm danh cho Phan Van An (MemberId: 16) tại buổi 3 - REQ-2026-001',
   '2026-05-01 07:50:00'),

  -- ===== entity_type=3: AUTH SESSION =====
  (1,'LOGIN',3,1,
   'Người dùng manager@fpt.edu.vn đã đăng nhập từ thiết bị MacBook Pro (macOS)',
   '2026-05-01 08:00:00'),
  (6,'LOGIN',3,2,
   'Người dùng tl.drone@fpt.edu.vn đã đăng nhập từ thiết bị iPhone 15 (iOS)',
   '2026-05-01 07:50:00'),
  (4,'LOGOUT',3,3,
   'Người dùng pc1@fpt.edu.vn đã đăng xuất khỏi thiết bị Chrome Windows (web)',
   '2026-05-01 18:00:00'),

  -- ===== entity_type=4: BORROWING =====
  (2,'CREATE_BORROWING',4,1,
   'Vu Hoang Long đã mượn 1 thiết bị từ Tran Quoc Bao (MemberId: 2) từ 20/03/2026 đến 23/03/2026. Thiết bị: EQ-TELLO-003. Session: REQ-2026-001',
   '2026-05-01 07:00:00'),
  (2,'CREATE_BORROWING',4,2,
   'Trinh Van Nam đã mượn 1 thiết bị từ Tran Quoc Bao (MemberId: 2) từ 08/05/2026 đến 15/05/2026. Thiết bị: EQ-DOBOT-003. Session: REQ-2026-002',
   '2026-05-01 09:00:00'),
  (3,'CREATE_BORROWING',4,3,
   'Bui Van Hung đã mượn 1 thiết bị từ Nguyen Lan Anh (MemberId: 3) từ 20/03/2026 đến 22/03/2026. Thiết bị: EQ-RPI-002. Session: REQ-2026-009',
   '2026-05-01 13:00:00'),
  (2,'CREATE_BORROWING',4,4,
   'Trinh Van Nam đã mượn 1 thiết bị từ Tran Quoc Bao (MemberId: 2) từ 01/05/2026 đến 06/05/2026. Thiết bị: EQ-UARM-002. Session: REQ-2026-002',
   '2026-05-01 09:00:00'),
  (2,'ADD_EQUIPMENT_TO_BORROWING',4,1,
   'Tran Quoc Bao đã thêm thiết bị vào phiếu mượn (BorrowingId: 1). Thiết bị: EQ-TELLO-003 (Id: 3).',
   '2026-05-01 07:02:00'),
  (2,'UPDATE_EQUIPMENT_BORROWING',4,1,
   'Tran Quoc Bao đã cập nhật trạng thái thiết bị trong phiếu mượn (BorrowingId: 1). Chi tiết: {EBId: 1 → Returned}.',
   '2026-05-01 16:30:00'),
  (3,'UPDATE_EQUIPMENT_BORROWING',4,3,
   'Nguyen Lan Anh đã cập nhật trạng thái thiết bị trong phiếu mượn (BorrowingId: 3). Chi tiết: {EBId: 3 → Lost}.',
   '2026-05-01 08:05:00'),
  (2,'UPDATE_EQUIPMENT_BORROWING',4,4,
   'Tran Quoc Bao đã cập nhật trạng thái thiết bị trong phiếu mượn (BorrowingId: 4). Chi tiết: {EBId: 4 → Damaged}.',
   '2026-05-01 10:00:00'),

  -- ===== entity_type=5: CATEGORY =====
  (1,'CREATE_CATEGORY',5,1,'Nguyen Van Minh đã tạo category "Drone & UAV" (ID: 1).','2026-05-01 09:00:00'),
  (1,'UPDATE_CATEGORY',5,3,
   'Nguyen Van Minh đã cập nhật category "Thiet bi Dien tu" (ID: 3). Thay đổi: {Mô tả: "cũ" → "Arduino, Raspberry Pi, cam bien va linh kien dien tu"}.',
   '2026-05-01 10:00:00'),
  (1,'DELETE_CATEGORY',5,99,'Nguyen Van Minh đã xóa category "Test Category" (ID: 99).','2026-05-01 11:00:00'),

  -- ===== entity_type=6: COURSE =====
  (1,'CREATE_COURSE',6,1,
   'Nguyen Van Minh đã tạo khóa học "Drone Co Ban" (Code: CRS-DRONE-BAS). SubjectIds: 1, 2.',
   '2026-05-01 09:30:00'),
  (1,'UPDATE_COURSE',6,2,
   'Nguyen Van Minh đã cập nhật thông tin khóa học "Drone Lap Trinh Nang Cao" (Code: CRS-DRONE-ADV). Thay đổi: {Description: "cũ" → "Lap trinh drone tu dong: Tello SDK, ArduPilot, Mission Planner."}.',
   '2026-05-01 14:00:00'),
  (1,'DEACTIVATE_COURSE',6,5,
   'Nguyen Van Minh đã đổi trạng thái hoạt động khóa học "STEM Summer Camp" (Code: CRS-STEM-CAMP). Trạng thái: Hoạt động → Không hoạt động.',
   '2026-05-01 10:00:00'),
  (1,'ACTIVATE_COURSE',6,5,
   'Nguyen Van Minh đã đổi trạng thái hoạt động khóa học "STEM Summer Camp" (Code: CRS-STEM-CAMP). Trạng thái: Không hoạt động → Hoạt động.',
   '2026-05-01 09:00:00'),
  (1,'DELETE_COURSE',6,99,'Nguyen Van Minh đã xóa khóa học "Test Course" (CourseId: 99).','2026-05-01 15:00:00'),

  -- ===== entity_type=7: EQUIPMENT =====
  (2,'CREATE_EQUIPMENT',7,1,
   'Tran Quoc Bao đã tạo thiết bị "DJI Tello EDU #1" (Code: EQ-TELLO-001). CategoryId: 1.',
   '2026-05-01 10:00:00'),
  (2,'CREATE_EQUIPMENT',7,8,
   'Tran Quoc Bao đã tạo thiết bị "Dobot Magician #1" (Code: EQ-DOBOT-001). CategoryId: 2.',
   '2026-05-01 10:15:00'),
  (2,'UPDATE_EQUIPMENT',7,3,
   'Tran Quoc Bao đã cập nhật thông tin thiết bị "DJI Tello EDU #3" (ID: 3). Thay đổi: {Mô tả: cũ → mới}.',
   '2026-05-01 11:00:00'),
  (2,'UPDATE_EQUIPMENT_STATUS',7,6,
   'Tran Quoc Bao đã cập nhật trạng thái thiết bị "Drone dua Eachine E010 #2" (ID: 6). Trạng thái: Available → Unavailable. (Hệ thống đã tạm huỷ 0 lịch đặt trong tương lai).',
   '2026-05-01 09:00:00'),
  (3,'UPDATE_EQUIPMENT_STATUS',7,14,
   'Nguyen Lan Anh đã cập nhật trạng thái thiết bị "Raspberry Pi 4B 8GB #2" (ID: 14). Trạng thái: Borrowed → Lost. (Hệ thống đã tạm huỷ 0 lịch đặt trong tương lai).',
   '2026-05-01 08:10:00'),
  (2,'UPDATE_EQUIPMENT_STATUS',7,12,
   'Tran Quoc Bao đã cập nhật trạng thái thiết bị "uArm Swift Pro #2" (ID: 12). Trạng thái: Borrowed → Damaged. (Hệ thống đã tạm huỷ 0 lịch đặt trong tương lai).',
   '2026-05-01 10:05:00'),

  -- ===== entity_type=8: RESERVATION =====
  (1,'CREATE_RESERVATION',8,1,
   'Nguyen Van Minh đã tạo lịch đặt thiết bị (ReservationId: 1) từ 15/03 07:30 đến 10:30. Thiết bị: EQ-TELLO-001, EQ-TELLO-002. Session: Buổi 1 - REQ-2026-001.',
   '2026-05-01 09:30:00'),
  (1,'CREATE_RESERVATION',8,4,
   'Nguyen Van Minh đã tạo lịch đặt thiết bị (ReservationId: 4) từ 31/03 13:00 đến 16:00. Thiết bị: EQ-TELLO-001, EQ-TELLO-002. Session: Buổi 1 - REQ-2026-003.',
   '2026-05-01 09:30:00'),
  (1,'CREATE_RESERVATION',8,7,
   'Nguyen Van Minh đã tạo lịch đặt thiết bị (ReservationId: 7) từ 29/03 07:30 đến 10:30. Thiết bị: EQ-TELLO-003, EQ-TELLO-004. Session: Buổi 1 - REQ-2026-006.',
   '2026-05-01 09:30:00'),
  (1,'UPDATE_RESERVATION',8,1,
   'Nguyen Van Minh đã cập nhật lịch đặt (ReservationId: 1). Thay đổi: Thời gian: 07:00-10:00 → 07:30-10:30.',
   '2026-05-01 09:35:00'),

  -- ===== entity_type=9: EVENT =====
  (1,'CREATE_EVENT',9,1,
   'Nguyen Van Minh đã tạo sự kiện "Drone Racing & Show 2026" (EventId: 1, Code: EVT-DRONECON-2026). Số buổi: 3. Chi tiết: Khai mac, Vong loai, Chung ket.',
   '2026-05-01 09:00:00'),
  (1,'UPDATE_EVENT',9,2,
   'Nguyen Van Minh đã cập nhật sự kiện "Robot Arm Challenge 2026" (EventId: 2, Code: EVT-ARMBOT-2026). Thay đổi: Description: "cũ" → mới.',
   '2026-05-01 10:00:00'),
  (1,'ACTIVATE_EVENT',9,3,
   'Nguyen Van Minh đã kích hoạt sự kiện "STEM Festival 2026" (EventId: 3, Code: EVT-STEMFEST-2026). Trạng thái: Không hoạt động → Hoạt động.',
   '2026-05-01 11:00:00'),
  (1,'DEACTIVATE_EVENT',9,3,
   'Nguyen Van Minh đã vô hiệu hóa sự kiện "STEM Festival 2026" (EventId: 3, Code: EVT-STEMFEST-2026). Trạng thái: Hoạt động → Không hoạt động.',
   '2026-05-01 15:00:00'),
  (1,'DELETE_EVENT',9,99,'Nguyen Van Minh đã xóa sự kiện "Test Event" (EventId: 99).','2026-05-01 16:00:00'),

  -- ===== entity_type=10: USER =====
  (1,'CREATE_USER',10,6,
   'Nguyen Van Minh đã tạo user ''tl.drone@fpt.edu.vn'' với roleId 2. MemberInfo: Le Anh Khoa - Team Drone & UAV.',
   '2026-05-01 09:00:00'),
  (1,'CREATE_USER',10,2,
   'Nguyen Van Minh đã tạo user ''equipmgr1@fpt.edu.vn'' với roleId 6. MemberInfo: Tran Quoc Bao.',
   '2026-05-01 09:10:00'),
  (5,'FORGOT_PASSWORD',10,5,
   'Yêu cầu OTP reset mật khẩu cho email ''pc2@fpt.edu.vn''.',
   '2026-05-01 08:00:00'),
  (5,'RESET_PASSWORD',10,5,
   'User ''pc2@fpt.edu.vn'' đã reset mật khẩu thành công.',
   '2026-05-01 08:05:00'),
  (8,'CHANGE_PASSWORD',10,8,
   'User ''teacher.drone1@fpt.edu.vn'' đã tự đổi mật khẩu.',
   '2026-05-01 14:00:00'),
  (1,'ACTIVATE_USER',10,16,
   'Nguyen Van Minh đã kích hoạt tài khoản ''ta.drone1@fpt.edu.vn''.',
   '2026-05-01 09:30:00'),
  (1,'DEACTIVATE_USER',10,20,
   'Nguyen Van Minh đã vô hiệu hóa tài khoản ''ta.drone5@fpt.edu.vn''.',
   '2026-05-01 11:00:00'),
  (1,'ASSIGN_ROLE',10,20,
   'Quản lý ''manager@fpt.edu.vn'' đã gán vai trò cho User ''ta.drone5@fpt.edu.vn'' từ ''ta'' → ''teacher''.',
   '2026-05-01 10:00:00'),

  -- ===== entity_type=11: MEMBER =====
  (8,'UPDATE_MEMBER',11,8,
   'teacher.drone1@fpt.edu.vn đã cập nhật thông tin cá nhân. Thay đổi: {Số điện thoại: "0901111005" → "0909111005"}.',
   '2026-05-01 14:05:00'),
  (7,'UPDATE_MEMBER',11,7,
   'tl.armbot@fpt.edu.vn đã cập nhật thông tin cá nhân. Thay đổi: {Mã ngân hàng: "TCB" → "VCB"; Tên ngân hàng: "Techcombank" → "Vietcombank"}.',
   '2026-05-01 09:00:00'),

  -- ===== entity_type=12: REQUEST =====
  (4,'CREATE_REQUEST',12,1,
   'PC Nguyen Thi Hoa đã tạo yêu cầu REQ-2026-001 "Drone Co Ban - THPT Le Quy Don" cho khóa CRS-DRONE-BAS. Số buổi: 3.',
   '2026-05-01 10:00:00'),
  (5,'CREATE_REQUEST',12,2,
   'PC Tran Minh Duc đã tạo yêu cầu REQ-2026-002 "ArmBot Co Ban - THPT Tran Dai Nghia" cho khóa CRS-ARM-BAS. Số buổi: 2.',
   '2026-05-01 09:00:00'),
  (4,'CREATE_REQUEST',12,3,
   'PC Nguyen Thi Hoa đã tạo yêu cầu REQ-2026-003 "Drone Lap Trinh - THPT NTMK" cho khóa CRS-DRONE-ADV. Số buổi: 3.',
   '2026-05-01 14:00:00'),
  (5,'CREATE_REQUEST',12,4,
   'PC Tran Minh Duc đã tạo yêu cầu REQ-2026-004 "ArmBot Nang Cao - THPT Gia Dinh" cho khóa CRS-ARM-ADV. Số buổi: 2.',
   '2026-05-01 10:00:00'),
  (4,'CREATE_REQUEST',12,5,
   'PC Nguyen Thi Hoa đã tạo yêu cầu REQ-2026-005 "ArmBot Co Ban - THCS Nguyen Du" cho khóa CRS-ARM-BAS. Số buổi: 2.',
   '2026-05-01 11:00:00'),
  (5,'CREATE_REQUEST',12,6,
   'PC Tran Minh Duc đã tạo yêu cầu REQ-2026-006 "Drone Co Ban - THPT Binh Thanh" cho khóa CRS-DRONE-BAS. Số buổi: 2.',
   '2026-05-01 14:00:00'),
  (4,'CREATE_REQUEST',12,7,
   'PC Nguyen Thi Hoa đã tạo yêu cầu REQ-2026-007 "STEM Summer Camp 2026" cho khóa CRS-STEM-CAMP. Số buổi: 3.',
   '2026-05-01 09:00:00'),
  (5,'CREATE_REQUEST',12,8,
   'PC Tran Minh Duc đã tạo yêu cầu REQ-2026-008 "Drone Racing & Show 2026" cho sự kiện EVT-DRONECON-2026. Số buổi: 1.',
   '2026-05-01 08:30:00'),
  (4,'CREATE_REQUEST',12,9,
   'PC Nguyen Thi Hoa đã tạo yêu cầu REQ-2026-009 "Drone SDK - THPT Phan Dang Luu" cho khóa CRS-DRONE-ADV. Số buổi: 3.',
   '2026-05-01 14:00:00'),
  (4,'UPDATE_REQUEST',12,7,
   'PC Nguyen Thi Hoa đã cập nhật yêu cầu REQ-2026-007. Thay đổi: {TA yêu cầu: 5 → 3; Ngày bắt đầu: 05/04 → 12/04; Ghi chú: bổ sung sau phản hồi Manager lần 2}.',
   '2026-05-01 09:00:00'),
  (1,'REJECT_REQUEST',12,7,
   'Manager Nguyen Van Minh đã từ chối yêu cầu REQ-2026-007 lần 1. Lý do: Thời gian tổ chức trùng lịch nội bộ FSTEM ngày 10/05/2026.',
   '2026-05-01 10:00:00'),
  (1,'REJECT_REQUEST',12,7,
   'Manager Nguyen Van Minh đã từ chối yêu cầu REQ-2026-007 lần 2. Lý do: Số lượng TA yêu cầu (5) vượt khả năng cung ứng, vui lòng giảm xuống 3.',
   '2026-05-01 14:00:00'),
  (1,'APPROVE_REQUEST',12,1,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-001. Đã tạo 3 session và 3 reservation.',
   '2026-05-01 09:00:00'),
  (1,'APPROVE_REQUEST',12,2,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-002. Đã tạo 2 session.',
   '2026-05-01 10:00:00'),
  (1,'APPROVE_REQUEST',12,3,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-003. Đã tạo 3 session và 3 reservation.',
   '2026-05-01 09:00:00'),
  (1,'APPROVE_REQUEST',12,4,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-004. Đã tạo 2 session.',
   '2026-05-01 14:00:00'),
  (1,'APPROVE_REQUEST',12,5,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-005. Đã tạo 2 session.',
   '2026-05-01 09:00:00'),
  (1,'APPROVE_REQUEST',12,6,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-006. Đã tạo 2 session và 2 reservation.',
   '2026-05-01 09:00:00'),
  (1,'APPROVE_REQUEST',12,9,
   'Manager Nguyen Van Minh đã phê duyệt yêu cầu REQ-2026-009. Đã tạo 3 session.',
   '2026-05-01 14:00:00'),
  (1,'CANCEL_REQUEST',12,2,
   'Manager Nguyen Van Minh đã hủy yêu cầu REQ-2026-002. Lý do: Trường yêu cầu đổi lịch sang tháng 4. Đã hủy 2 session (Assigned → Cancelled).',
   '2026-05-01 15:00:00'),

  -- ===== entity_type=13: SESSION =====
  (5,'UPDATE_SESSION',13,6,
   'PC Tran Minh Duc đã cập nhật thông tin buổi học (SessionId: 6). Thay đổi: {Địa điểm: "NTMK - Lab 201" → "NTMK - Lab 203"}.',
   '2026-05-01 14:00:00'),
  (5,'UPDATE_SESSION',13,9,
   'PC Tran Minh Duc đã cập nhật thông tin buổi học (SessionId: 9). Thay đổi: {Ghi chú: "" → "Dobot pick-and-place Python SDK"}.',
   '2026-05-01 10:00:00'),
  (1,'CANCEL_SESSION',13,4,
   'Manager Nguyen Van Minh đã hủy buổi học (SessionId: 4) - Buổi 1 REQ-2026-002 do Request bị hủy.',
   '2026-05-01 15:01:00'),
  (1,'CANCEL_SESSION',13,5,
   'Manager Nguyen Van Minh đã hủy buổi học (SessionId: 5) - Buổi 2 REQ-2026-002 do Request bị hủy.',
   '2026-05-01 15:02:00'),
  (1,'CANCEL_SESSION',13,21,
   'Manager Nguyen Van Minh đã hủy buổi học (SessionId: 21) - Buổi 3 REQ-2026-009 do trường tổ chức sự kiện nội bộ.',
   '2026-05-01 10:00:00'),

  -- ===== entity_type=14: SKILL =====
  (1,'CREATE_SKILL',14,1,'Nguyen Van Minh đã tạo kỹ năng "Lap trinh Python" (ID: 1).','2026-05-01 09:00:00'),
  (1,'UPDATE_SKILL',14,9,
   'Nguyen Van Minh đã cập nhật thông tin kỹ năng "Computer Vision & OpenCV" (ID: 9). Thay đổi: {Mô tả: cũ → "Nhan dien vat the, tracking, xu ly anh realtime"}.',
   '2026-05-01 10:00:00'),
  (1,'ACTIVATE_SKILL',14,12,'Nguyen Van Minh đã kích hoạt kỹ năng "Bao tri drone & thiet bi" (ID: 12).','2026-05-01 09:00:00'),
  (1,'DEACTIVATE_SKILL',14,12,'Nguyen Van Minh đã vô hiệu hóa kỹ năng "Bao tri drone & thiet bi" (ID: 12).','2026-05-01 11:00:00'),
  (6,'ASSIGN_SKILL',14,9,
   'Le Anh Khoa đã gán kỹ năng "Computer Vision & OpenCV" (SkillId: 9) cho Bui Van Hung (MemberId: 10).',
   '2026-05-01 09:00:00'),

  -- ===== entity_type=15: SUBJECT_SESSION =====
  (1,'CREATE_SUBJECT_SESSION',15,1,
   'Nguyen Van Minh đã tạo buổi học mẫu "Drone CB - B1: Ly thuyet & Quy dinh" (ID: 1) cho môn SUB-D01.',
   '2026-05-01 10:00:00'),
  (1,'UPDATE_SUBJECT_SESSION',15,6,
   'Nguyen Van Minh đã cập nhật buổi học mẫu (ID: 6). Thay đổi: {Thời lượng: "1.5 hours" → "2 hours"}.',
   '2026-05-01 11:00:00'),
  (1,'DELETE_SUBJECT_SESSION',15,99,
   'Nguyen Van Minh đã xóa buổi học mẫu (ID: 99) của môn SUB-D03.',
   '2026-05-01 14:00:00'),

  -- ===== entity_type=16: SUBJECT =====
  (1,'CREATE_SUBJECT',16,1,
   'Nguyen Van Minh đã tạo môn học "Co ban ve Drone" (Code: SUB-D01). TopicId: 1.',
   '2026-05-01 09:15:00'),
  (1,'UPDATE_SUBJECT',16,5,
   'Nguyen Van Minh đã cập nhật thông tin môn học "Drone va Computer Vision" (Code: SUB-D05). Thay đổi: {TopicId: 2 → 8}.',
   '2026-05-01 10:00:00'),
  (1,'ACTIVATE_SUBJECT',16,10,'Nguyen Van Minh đã kích hoạt môn học "Computer Vision cho Robot" (Code: SUB-A05).','2026-05-01 09:00:00'),
  (1,'DEACTIVATE_SUBJECT',16,10,'Nguyen Van Minh đã vô hiệu hóa môn học "Computer Vision cho Robot" (Code: SUB-A05).','2026-05-01 15:00:00'),

  -- ===== entity_type=17: TASK_REPORT =====
  (8,'CREATE_TASK_REPORT',17,1,
   'Vu Hoang Long đã tạo task report "Bao cao Drone CB S1 - Le Quy Don" (ID: 1) với 2 expense.',
   '2026-05-01 11:00:00'),
  (16,'CREATE_TASK_REPORT',17,2,
   'Phan Van An đã tạo task report "Bao cao TA - Drone CB S1 - Le Quy Don" (ID: 2) với 1 expense.',
   '2026-05-01 11:30:00'),
  (8,'CREATE_TASK_REPORT',17,3,
   'Vu Hoang Long đã tạo task report "Bao cao Drone CB S2 - Le Quy Don" (ID: 3) với 1 expense.',
   '2026-05-01 11:00:00'),
  (8,'CREATE_TASK_REPORT',17,4,
   'Vu Hoang Long đã tạo task report "Bao cao Drone CB S3 - Le Quy Don" (ID: 4) với 1 expense.',
   '2026-05-01 11:00:00'),
  (10,'CREATE_TASK_REPORT',17,5,
   'Bui Van Hung đã tạo task report "Bao cao Drone SDK S1 - Phan Dang Luu" (ID: 5) với 1 expense.',
   '2026-05-01 16:00:00'),
  (10,'CREATE_TASK_REPORT',17,6,
   'Bui Van Hung đã tạo task report "Bao cao Drone SDK S2 - Phan Dang Luu" (ID: 6) với 2 expense.',
   '2026-05-01 16:00:00'),
  (8,'UPDATE_TASK_REPORT',17,3,
   'Vu Hoang Long đã cập nhật task report (ID: 3). Thay đổi: {Expense mua bang dinh: bổ sung hóa đơn và nộp lại}.',
   '2026-05-01 09:00:00'),
  (8,'DELETE_TASK_REPORT',17,99,
   'Vu Hoang Long đã xóa task report (ID: 99) cùng 0 expense.',
   '2026-05-01 10:30:00'),

  -- ===== entity_type=18: TEAM =====
  (1,'CREATE_TEAM',18,1,
   'Nguyen Van Minh đã tạo team (ID: 1, Name: ''Team Drone & UAV'', LeaderName: Le Anh Khoa (Id: 6)).',
   '2026-05-01 08:00:00'),
  (1,'CREATE_TEAM',18,2,
   'Nguyen Van Minh đã tạo team (ID: 2, Name: ''Team Arm Bot'', LeaderName: Pham Thi Ngoc (Id: 7)).',
   '2026-05-01 08:10:00'),
  (1,'UPDATE_TEAM',18,1,
   'Nguyen Van Minh đã cập nhật team "Team Drone & UAV" (ID: 1). Thay đổi: {Topic thêm: TopicId 9 - Lap trinh Python}.',
   '2026-05-01 09:00:00'),
  (1,'REMOVE_TEAM_MEMBERS',18,1,
   'Nguyen Van Minh đã xóa thành viên Luu Van Em (ID: 20) khỏi team (TeamId: 1).',
   '2026-05-01 10:00:00'),
  (1,'DELETE_TEAM',18,99,
   'Nguyen Van Minh đã xóa team "Test Team" (TeamId: 99).',
   '2026-05-01 16:00:00'),

  -- ===== entity_type=19: TOPIC =====
  (1,'CREATE_TOPIC',19,1,'Nguyen Van Minh đã tạo topic "Drone & UAV" (ID: 1).','2026-05-01 08:30:00'),
  (1,'UPDATE_TOPIC',19,8,
   'Nguyen Van Minh đã cập nhật topic (ID: 8). Thay đổi: Tên chủ đề: "Xu ly anh" thành "Xu ly hinh anh". Mô tả: cũ thành mới.',
   '2026-05-01 09:30:00'),
  (1,'ACTIVATE_TOPIC',19,10,'Nguyen Van Minh đã kích hoạt topic "Thiet ke 3D" (ID: 10).','2026-05-01 10:00:00'),
  (1,'DEACTIVATE_TOPIC',19,10,
   'Nguyen Van Minh đã vô hiệu hóa topic "Thiet ke 3D" (ID: 10). Liên kết bị ảnh hưởng: Subject: 0, Team: 0, EventSession: 0.',
   '2026-05-01 16:00:00'),
  (1,'DELETE_TOPIC',19,99,'Nguyen Van Minh đã xóa topic "Test Topic" (ID: 99).','2026-05-01 15:00:00'),

  -- ===== entity_type=20: TRANSACTION =====
  (1,'CREATE_TRANSACTION',20,1,
   'Nguyen Van Minh đã tạo transaction (ID: 1) - Chi phí: 150.000 VND cho "Van chuyen thiet bi S1". Wallet: Quy Team Drone & UAV.',
   '2026-05-01 09:00:00'),
  (8,'CREATE_TRANSACTION',20,8,
   'Vu Hoang Long đã tạo transaction (ID: 8) - Đóng góp: 200.000 VND vào Quy Dong Gop Member tháng 5/2026.',
   '2026-05-01 08:00:00'),
  (1,'UPDATE_TRANSACTION',20,5,
   'Nguyen Van Minh đã cập nhật transaction (ID: 5). Thay đổi: {Mô tả: "Mua canh quat" → "Mua canh quat thay the cho DJI Tello bi hong sau S2"}.',
   '2026-05-01 14:05:00'),
  (1,'APPROVE_TRANSACTION',20,1,
   'Nguyen Van Minh đã phê duyệt transaction (ID: 1) - Expense 150.000 VND van chuyen S1. Wallet Quy Team Drone cập nhật.',
   '2026-05-01 09:01:00'),
  (1,'REJECT_TRANSACTION',20,4,
   'Nguyen Van Minh đã từ chối transaction liên quan đến Expense mua bang dinh 90.000 VND. Lý do: thiếu hóa đơn hợp lệ.',
   '2026-05-01 10:00:00');
