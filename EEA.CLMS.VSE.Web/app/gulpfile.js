/// <binding BeforeBuild='default' ProjectOpened='watch' />
var gulp = require("gulp"),
    environments = require("gulp-environments"),
    gulpsass = require('gulp-sass')(require('sass')),
    rename = require("gulp-rename"),
    concat = require("gulp-concat"),
    gulpEsbuild = require("gulp-esbuild");

const production = environments.production;

const { parallel } = gulp;

function customCss() {
    return gulp.src([
        "./sass/**/navigation.scss",
        "./sass/**/footer.scss",
        "./sass/**/main.scss"])
        .pipe(gulpsass({
            includePaths: "node_modules",
            outputStyle: "compressed"
        }))
        .pipe(concat("custom.min.css"))
        .pipe(gulp.dest("../wwwroot/dist/css"));
}

function vendorCss() {
    return gulp.src(["./node_modules/bootstrap/dist/css/bootstrap.min.css",
        "./node_modules/@fortawesome/fontawesome-free/css/all.min.css",
        "./node_modules/jquery-ui-dist/jquery-ui.min.css",
        "./node_modules/datatables.net-dt/css/jquery.dataTables.min.css"])
        .pipe(gulpsass({
            includePaths: "node_modules",
            outputStyle: "compressed"
        }))
        .pipe(concat("vendor.min.css"))
        .pipe(gulp.dest("../wwwroot/dist/css"));
}

function login() {
    return gulp.src("./sass/**/login-page.scss")
        .pipe(gulpsass({
            includePaths: "node_modules",
            outputStyle: "compressed"
        }))
        .pipe(rename("login-page.min.css"))
        .pipe(gulp.dest("../wwwroot/dist/css"));
}

function fontawesome() {
    return gulp.src("./node_modules/@fortawesome/fontawesome-free/webfonts/*")
        .pipe(gulp.dest("../wwwroot/dist/webfonts"));
}

function datatables() {
    return gulp.src("node_modules/datatables.net-dt/images/*")
        .pipe(gulp.dest("../wwwroot/dist/images"));
}

function vendorjs() {
    return gulp.src(["./node_modules/jquery/dist/jquery.min.js",
        "./node_modules/jquery-ui-dist/jquery-ui.min.js",
        "./node_modules/jquery-ui-touch-punch/jquery.ui.touch-punch.min.js",
        "./node_modules/jquery-validation/dist/jquery.validate.min.js",
        "./node_modules/jquery-validation-unobtrusive/dist/jquery.validate.unobtrusive.min.js",
        "./node_modules/@popperjs/core/dist/umd/popper.min.js",
        "./node_modules/bootstrap/dist/js/bootstrap.min.js",
        "./node_modules/datatables.net-dt/js/dataTables.dataTables.min.js",
        "./node_modules/datatables.net/js/jquery.dataTables.min.js"])
        .pipe(concat("vendor.min.js"))
        .pipe(gulp.dest("../wwwroot/dist/js"));
}

function packjs() {
    return gulp.src("./js/main.js")
        .pipe(gulpEsbuild({
            outfile: "main.min.js",
            minify: production(),
            bundle: true
        }))
        .pipe(gulp.dest("../wwwroot/dist/js"));
}

gulp.task('default', parallel(vendorCss, customCss, login, fontawesome, datatables, vendorjs, packjs))

gulp.task('watch', function () {
    gulp.watch("./sass/**/*.scss", parallel(customCss, login));
    gulp.watch("./js/**/*.js", packjs);
});
