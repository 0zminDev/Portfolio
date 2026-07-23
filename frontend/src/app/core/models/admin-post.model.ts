export interface AdminPost {
  slug: string;
  title: string;
  date: string;
  tags: string[];
  excerpt: string | null;
  body: string;
}

export interface PublishPostRequest {
  title: string;
  date: string;
  tags: string[];
  excerpt: string | null;
  body: string;
}
