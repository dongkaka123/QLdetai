import React from 'react';
import { Mail, MapPin, Phone, Play } from 'lucide-react';

interface FooterProps {
  accountNote?: string;
}

// Chân trang đa cột kèm họa tiết Trống đồng Đông Sơn chìm, bám sát bố cục gốc https://mta.edu.vn/
export const MtaFooter: React.FC<FooterProps> = ({ accountNote }) => {
  const campuses = [
    'CS1: 236 Hoàng Quốc Việt, Phường Nghĩa Đô, Thành phố Hà Nội',
    'CS2: Đường Nguyễn Văn Linh, Phường Vĩnh Phúc, Tỉnh Phú Thọ',
    'CS3: 243A Hoàng Văn Thụ, Phường Tân Sơn Hòa, TP. Hồ Chí Minh',
    'CS4: Khu Kiều Mai, Phường Xuân Phương, Thành phố Hà Nội',
  ];

  const externalLinks = [
    { label: 'Cổng Thông tin điện tử Bộ Quốc phòng', href: 'https://bqp.vn/' },
    { label: 'Bộ Giáo dục và Đào tạo', href: 'https://moet.gov.vn/' },
    { label: 'Cổng Thông tin điện tử Học viện Kỹ thuật Quân sự', href: 'https://mta.edu.vn/' },
    { label: 'Chuyên trang Nghiên cứu Khoa học – HVKTQS', href: 'https://mta.edu.vn/nghien-cuu' },
    { label: 'Chuyên trang Học viên, Sinh viên – HVKTQS', href: 'https://mta.edu.vn/hoc-vien-sinh-vien' },
  ];

  return (
    <footer
      className="relative bg-[#005F37] text-white mt-14 overflow-hidden no-print"
      style={{
        backgroundImage: "url('/trong-dong.svg')",
        backgroundPosition: 'center center',
        backgroundRepeat: 'no-repeat',
        backgroundSize: '540px 540px',
      }}
    >
      <div className="max-w-[1380px] mx-auto px-6 lg:px-10 pt-10 pb-8 relative z-10">
        {/* Tầng 1: Cụm Thương hiệu Học viện & 3 Cột Liên hệ ngang */}
        <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-8 pb-8 border-b border-white/15">
          <div className="flex items-center gap-3.5">
            <img
              src="/logo-mta.png"
              alt="Logo Học viện Kỹ thuật Quân sự"
              className="w-16 h-16 object-contain shrink-0"
            />
            <div>
              <div className="text-base font-bold tracking-wide uppercase text-white leading-snug">
                HỌC VIỆN KỸ THUẬT QUÂN SỰ
              </div>
              <div className="text-xs font-bold tracking-wider uppercase text-[#fcbb00] mt-1">
                MILITARY TECHNICAL ACADEMY
              </div>
            </div>
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-3 gap-6 lg:gap-14 text-sm">
            <div>
              <div className="font-semibold text-white mb-2">Email</div>
              <div className="flex items-center gap-2 text-white/90 text-xs">
                <Mail className="w-4 h-4 text-white/80 shrink-0 stroke-[1.6]" />
                <span>info@mta.edu.vn</span>
              </div>
            </div>

            <div>
              <div className="font-semibold text-white mb-2">Quản lý KHQS</div>
              <div className="flex items-center gap-2 text-white/90 text-xs">
                <Phone className="w-4 h-4 text-white/80 shrink-0 stroke-[1.6]" />
                <span>069.515200</span>
              </div>
            </div>

            <div>
              <div className="font-semibold text-white mb-2">Đào tạo</div>
              <div className="flex items-center gap-2 text-white/90 text-xs">
                <Phone className="w-4 h-4 text-white/80 shrink-0 stroke-[1.6]" />
                <span>069.515200</span>
              </div>
            </div>
          </div>
        </div>

        {/* Tầng 2: Cơ sở Học viện & Liên kết đơn vị */}
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-8 pt-8">
          <div className="lg:col-span-7 space-y-3">
            <h4 className="text-base font-semibold text-white mb-3">Cơ sở Học viện</h4>
            {campuses.map((cs) => (
              <div key={cs} className="flex items-start gap-2.5 text-xs text-white/90 leading-relaxed">
                <MapPin className="w-4 h-4 text-white/80 shrink-0 mt-0.5 stroke-[1.6]" />
                <span>{cs}</span>
              </div>
            ))}
          </div>

          <div className="lg:col-span-5 space-y-2.5">
            <h4 className="text-base font-semibold text-white mb-3">Liên kết</h4>
            {externalLinks.map((lnk) => (
              <a
                key={lnk.label}
                href={lnk.href}
                target="_blank"
                rel="noreferrer"
                className="flex items-center gap-2.5 text-xs text-white/90 hover:text-[#fcbb00] transition-colors py-0.5"
              >
                <Play className="w-2.5 h-2.5 fill-current shrink-0" />
                <span>{lnk.label}</span>
              </a>
            ))}
          </div>
        </div>
      </div>

      {/* Tầng 3: Dải bản quyền dưới cùng */}
      <div className="border-t border-[#021f16]/45 bg-[#044b2c]/55 py-3 px-6 text-center text-xs text-white/85">
        © 2025–2026 Copyright by Military Technical Academy · Hệ thống Quản lý Đề tài NCKH Học viên,
        Sinh viên{accountNote ? ` (${accountNote})` : ''}
      </div>
    </footer>
  );
};
